param([Parameter(Mandatory=$true)][string]$ProfilePath)
$ErrorActionPreference = 'Stop'
if (Get-Process | Where-Object { $_.ProcessName -like '*Against the Storm*' }) { throw 'Close the game before installing.' }
$profile = (Resolve-Path -LiteralPath $ProfilePath).Path
if (!(Test-Path -LiteralPath (Join-Path $profile 'BepInEx/core/BepInEx.dll'))) { throw 'Expected an existing BepInEx profile.' }
$source = Join-Path (Split-Path -Parent $PSScriptRoot) 'src/ExpandedPostgame/bin/Release/net472/Reman.ExpandedPostgame.dll'
if (!(Test-Path -LiteralPath $source)) { throw 'Build the mod first.' }
$targetFolder = Join-Path $profile 'BepInEx/plugins/Reman-ExpandedPostgame'
New-Item -ItemType Directory -Path $targetFolder -Force | Out-Null
$target = Join-Path $targetFolder 'Reman.ExpandedPostgame.dll'
if (Test-Path -LiteralPath $target) {
    $backup = Join-Path (Split-Path -Parent $PSScriptRoot) ('backups/' + (Get-Date -Format yyyyMMdd-HHmmss))
    New-Item -ItemType Directory -Path $backup -Force | Out-Null
    Copy-Item -LiteralPath $targetFolder -Destination (Join-Path $backup 'Reman-ExpandedPostgame') -Recurse
}
$assets = Join-Path (Split-Path -Parent $source) 'assets'
if (!(Test-Path -LiteralPath (Join-Path $assets 'textures/manifest.tsv'))) { throw 'Packaged textures missing. Build the mod with its assets before installing.' }
if (!(Test-Path -LiteralPath (Join-Path $assets 'outpost/citadel.mesh.gz'))) { throw 'Original Outpost mesh missing. Rebuild with assets/outpost present.' }
Copy-Item -LiteralPath $assets -Destination $targetFolder -Recurse -Force
Copy-Item -LiteralPath $source -Destination $target -Force
Write-Output "Installed Expanded Postgame to $target"
