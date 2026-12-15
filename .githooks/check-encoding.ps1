param([switch] $Fix)

$ErrorActionPreference = 'Stop'
$utf8 = [Text.UTF8Encoding]::new($false, $true)

function Read-GitBytes([string] $Arguments, [byte[]] $InputBytes) {
    $info = [Diagnostics.ProcessStartInfo]::new('git', $Arguments)
    $info.UseShellExecute = $false
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardInput = $PSBoundParameters.ContainsKey('InputBytes')
    $process = [Diagnostics.Process]::Start($info)
    $output = [IO.MemoryStream]::new()
    try {
        if ($info.RedirectStandardInput) {
            $process.StandardInput.BaseStream.Write($inputBytes, 0, $inputBytes.Length)
            $process.StandardInput.Close()
        }
        $process.StandardOutput.BaseStream.CopyTo($output)
        $process.WaitForExit()
        if ($process.ExitCode -ne 0) { throw "git $Arguments failed ($($process.ExitCode))" }
        return ,$output.ToArray()
    } finally {
        $output.Dispose()
        $process.Dispose()
    }
}

$changed = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($path in $utf8.GetString((Read-GitBytes 'diff --cached --name-only --diff-filter=ACMRT -z')).Split([char]0)) {
    [void] $changed.Add($path)
}

function Test-Utf8Bom([byte[]] $Bytes) {
    return $Bytes.Length -ge 3 -and $Bytes[0] -eq 239 -and $Bytes[1] -eq 187 -and $Bytes[2] -eq 191
}

function Set-Utf8Bom([byte[]] $Bytes, [bool] $WithBom) {
    if ($WithBom) {
        return ,([byte[]] (@(239, 187, 191) + $Bytes))
    }
    $result = [byte[]]::new($Bytes.Length - 3)
    [Array]::Copy($Bytes, 3, $result, 0, $result.Length)
    return ,$result
}

$fixes = [Collections.Generic.List[object]]::new()
$failed = $false
foreach ($entry in $utf8.GetString((Read-GitBytes 'ls-files --stage -z')).Split([char]0)) {
    if (!$entry) { continue }
    $metadata, $path = $entry -split "`t", 2
    $mode, $blob, $stage = $metadata -split ' '
    if (!$changed.Contains($path) -or $stage -ne '0' -or $mode -notin '100644', '100755') { continue }

    $attr = $utf8.GetString((Read-GitBytes 'check-attr --cached -z --stdin text' -InputBytes ($utf8.GetBytes($path + [char]0)))).Split([char]0)
    if ($attr[2] -eq 'unset') { continue }

    $bytes = Read-GitBytes "cat-file blob $blob"
    $hasBom = Test-Utf8Bom $bytes
    $offset = 0
    if ($hasBom) { $offset = 3 }
    $shebang = $bytes.Length -ge ($offset + 2) -and $bytes[$offset] -eq 35 -and $bytes[($offset + 1)] -eq 33
    $name = ($path -split '/')[-1]
    $bomFree = $shebang -or $name -match '\.(json|sh|bash|conf|Dockerfile)$' -or
        $name -match '^Dockerfile(\.|$)' -or $name -in '.dockerignore', '.gitattributes', '.gitignore', '.editorconfig'

    $valid = [Array]::IndexOf($bytes, [byte]0) -lt 0
    try {
        [void] $utf8.GetCharCount($bytes)
    } catch [Text.DecoderFallbackException] {
        $valid = $false
    }
    if ($valid -and $hasBom -ne $bomFree) { continue }

    if ($valid -and $Fix) {
        $fixes.Add([pscustomobject] @{
            Path = $path
            Mode = $mode
            WithBom = !$bomFree
            Bytes = (Set-Utf8Bom $bytes (!$bomFree))
        })
    } else {
        $expected = 'UTF-8 with BOM'
        if ($bomFree) { $expected = 'UTF-8 without BOM' }
        [Console]::Error.WriteLine("${path}: expected $expected")
        $failed = $true
    }
}
if ($failed) { exit 1 }
if ($fixes.Count -eq 0) { exit 0 }

$unstaged = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($path in $utf8.GetString((Read-GitBytes 'diff --name-only -z')).Split([char]0)) {
    [void] $unstaged.Add($path)
}

# Replace the staged blobs directly. Running git add here would stage unstaged edits.
$index = [Text.StringBuilder]::new()
foreach ($correction in $fixes) {
    $blob = $utf8.GetString((Read-GitBytes 'hash-object -w --stdin' -InputBytes $correction.Bytes)).Trim()
    [void] $index.Append("$($correction.Mode) $blob`t$($correction.Path)`0")
}
[void] (Read-GitBytes 'update-index -z --index-info' -InputBytes ($utf8.GetBytes($index.ToString())))

foreach ($correction in $fixes) {
    if (!$unstaged.Contains($correction.Path)) {
        $file = Get-Item -LiteralPath $correction.Path -ErrorAction SilentlyContinue
        if ($file -is [IO.FileInfo] -and !($file.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            $bytes = [IO.File]::ReadAllBytes($file.FullName)
            if ((Test-Utf8Bom $bytes) -ne $correction.WithBom) {
                [IO.File]::WriteAllBytes($file.FullName, (Set-Utf8Bom $bytes $correction.WithBom))
            }
        }
    }
    [Console]::WriteLine("$($correction.Path): normalized UTF-8 BOM")
}
