$ErrorActionPreference = 'Stop'
$utf8 = [Text.UTF8Encoding]::new($false, $true)

function Read-GitBytes([string] $Arguments, [string] $InputPath) {
    $info = [Diagnostics.ProcessStartInfo]::new('git', $Arguments)
    $info.UseShellExecute = $false
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardInput = $PSBoundParameters.ContainsKey('InputPath')
    $process = [Diagnostics.Process]::Start($info)
    $output = [IO.MemoryStream]::new()
    try {
        if ($info.RedirectStandardInput) {
            $inputBytes = $utf8.GetBytes($InputPath + [char]0)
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

$failed = $false
foreach ($entry in $utf8.GetString((Read-GitBytes 'ls-files --stage -z')).Split([char]0)) {
    if (!$entry) { continue }
    $metadata, $path = $entry -split "`t", 2
    $mode, $blob, $stage = $metadata -split ' '
    if (!$changed.Contains($path) -or $stage -ne '0' -or $mode -notin '100644', '100755') { continue }

    $attr = $utf8.GetString((Read-GitBytes 'check-attr --cached -z --stdin text' -InputPath $path)).Split([char]0)
    if ($attr[2] -eq 'unset') { continue }

    $bytes = Read-GitBytes "cat-file blob $blob"
    $hasBom = $bytes.Length -ge 3 -and $bytes[0] -eq 239 -and $bytes[1] -eq 187 -and $bytes[2] -eq 191
    $offset = 0
    if ($hasBom) { $offset = 3 }
    $shebang = $bytes.Length -ge ($offset + 2) -and $bytes[$offset] -eq 35 -and $bytes[($offset + 1)] -eq 33
    $name = ($path -split '/')[-1]
    $bomFree = $shebang -or $name -match '\.(json|sh|bash|conf|Dockerfile)$' -or
        $name -match '^Dockerfile(\.|$)' -or $name -in '.dockerignore', '.gitattributes', '.gitignore', '.editorconfig'

    $valid = $hasBom -ne $bomFree -and [Array]::IndexOf($bytes, [byte]0) -lt 0
    try {
        [void] $utf8.GetCharCount($bytes)
    } catch [Text.DecoderFallbackException] {
        $valid = $false
    }
    if (!$valid) {
        $expected = 'UTF-8 with BOM'
        if ($bomFree) { $expected = 'UTF-8 without BOM' }
        [Console]::Error.WriteLine("${path}: expected $expected")
        $failed = $true
    }
}
exit [int] $failed
