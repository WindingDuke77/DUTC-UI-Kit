# Draws your script's LCD screens to PNG without starting the game: compiles the scripts
# together with their preview scenarios, runs the real Draw* code on a recording surface and
# paints the recorded sprites with the fonts and textures of YOUR Space Engineers install.
#   .\preview.ps1                             scripts + scenarios from ..\pbkit.psd1
#   .\preview.ps1 -Config my.psd1 -Out pngs   your own table, your own output folder
# PNGs land in <config folder>\out\png unless -Out is given.
param([string]$Config = "", [string]$Out = "")

$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$r = Join-Path $here "render"
if ($Config -eq "") { $Config = Join-Path (Split-Path $here) "pbkit.psd1" }
$Config = (Resolve-Path $Config).Path
$base = Split-Path $Config
$cfg = Import-PowerShellDataFile $Config
if ($Out -eq "") { $Out = Join-Path $base "out\png" }
$json = Join-Path $r "out\json"

& (Join-Path $here "check.ps1") -Config $Config -GenOnly | Out-Null
if ($LASTEXITCODE -ne 0) { & (Join-Path $here "check.ps1") -Config $Config -GenOnly; exit 2 }

# scenario files (wildcards allowed), relative to the config file; MSBuild reads the variable
$env:PBScenarios = (@($cfg.Scenarios) | ForEach-Object {
    # the folder is made absolute, the file part (it may hold a *) is put back as it is
    Join-Path ([IO.Path]::GetFullPath([IO.Path]::Combine($base, (Split-Path $_)))) (Split-Path $_ -Leaf) }) -join ';'
$build = & dotnet build (Join-Path $r "pbrender.csproj") -nologo -v q -clp:NoSummary -o (Join-Path $r "bin") 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) {
    $build -split "`r?`n" | Where-Object { $_ -match ': error ' } | ForEach-Object { ($_ -replace '\s*\[[^\]]*\.csproj\]$', '').Trim() } | Select-Object -Unique
    Write-Output "PREVIEW BUILD FAILED"; exit 1
}
if (Test-Path $json) { Remove-Item $json -Recurse -Force }
& (Join-Path $r "bin\pbrender.exe") $json
$fails = $LASTEXITCODE
# "rendered x" lines are noise; anything else (an unknown texture name...) is worth seeing
& python (Join-Path $r "render.py") $json $Out | Where-Object { $_ -notmatch '^rendered ' }
if ($LASTEXITCODE -ne 0) { Write-Output "RENDER FAILED (python + Pillow needed: pip install pillow)"; exit 1 }
Write-Output ("previews -> {0}" -f $Out)
if ($fails -ne 0) { Write-Output "$fails screen(s) FAILED"; exit 1 }
exit 0
