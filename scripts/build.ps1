param([Parameter(Mandatory=$true)][string]$GamePath)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if (!(Test-Path -LiteralPath (Join-Path $repoRoot 'assets/textures/manifest.tsv'))) { throw 'Packaged textures missing. Restore the assets directory or run scripts/bake-textures.py first.' }

python (Join-Path $repoRoot 'scripts/validate-outpost.py')
if ($LASTEXITCODE -ne 0) { throw 'Outpost asset audit failed' }

dotnet build (Join-Path $repoRoot 'src/ExpandedPostgame/ExpandedPostgame.csproj') -c Release --nologo "-p:GamePath=$GamePath"
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
dotnet run --project (Join-Path $repoRoot 'tests/ExpandedPostgame.Tests/ExpandedPostgame.Tests.csproj') -c Release
if ($LASTEXITCODE -ne 0) { throw 'Core checks failed' }
