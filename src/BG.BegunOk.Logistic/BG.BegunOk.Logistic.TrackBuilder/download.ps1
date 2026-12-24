param(
    [string]$Bounds = '56.34,84.82,56.59,85.18',
    [switch]$Addresses,
    [string]$Source = 'https://maps.vk.com/osm/tools/overpass/api/interpreter'
)

$ErrorActionPreference = 'Stop'
if ($Bounds -notmatch '^-?\d+(\.\d+)?(,-?\d+(\.\d+)?){3}$') {
    throw 'Bounds must be south,west,north,east.'
}

$directory = Join-Path $PSScriptRoot 'data'
New-Item -ItemType Directory -Force $directory | Out-Null
$baseName = if ($Addresses) { 'addresses' } else { 'tomsk' }
$temporary = Join-Path $directory "$baseName.tmp"
$destination = Join-Path $directory "$baseName.json"
$highways = 'primary|primary_link|secondary|secondary_link|tertiary|tertiary_link|unclassified|residential|living_street|service|pedestrian|track|footway|path|steps|cycleway|corridor'
$query = '[out:json][timeout:60];way["highway"~"^(' + $highways + ')$"](' + $Bounds + ');(._;>;);out body;'

if ($Addresses) {
    $query = '[out:json][timeout:60];nwr["addr:street"]["addr:housenumber"](' + $Bounds + ');out center;'
}

try {
    Invoke-WebRequest $Source -Method Post -Body @{ data = $query } -TimeoutSec 90 -OutFile $temporary `
        -UserAgent 'BegunOk-Tomsk-TrackBuilder/0.1'
    $snapshot = Get-Content -LiteralPath $temporary -Raw | ConvertFrom-Json
    if ($snapshot.remark -or !$snapshot.elements.Count -or (!$Addresses -and !($snapshot.elements | Where-Object type -eq 'way' | Select-Object -First 1))) {
        throw 'Overpass returned an incomplete snapshot.'
    }
    Move-Item -LiteralPath $temporary -Destination $destination -Force
    "Loaded $($snapshot.elements.Count) elements into $destination"
}
finally {
    if (Test-Path -LiteralPath $temporary) {
        Remove-Item -LiteralPath $temporary
    }
}
