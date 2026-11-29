# One command that checks this repo: the starter carries the kit unchanged, everything
# compiles against your Space Engineers install, the previews render with their self-checks,
# and the scripts the designer page writes compile and draw too.
#   powershell -ExecutionPolicy Bypass -File verify.ps1
$ErrorActionPreference = 'Stop'
$kit = [IO.File]::ReadAllText("$PSScriptRoot\kit\DutcScreenKit.cs").Replace("`r`n", "`n").Trim()
$starter = [IO.File]::ReadAllText("$PSScriptRoot\starter\Script.cs").Replace("`r`n", "`n")
if (-not $starter.Contains($kit)) { Write-Output "FAIL: starter\Script.cs does not contain kit\DutcScreenKit.cs unchanged"; exit 1 }
Write-Output "starter contains the kit unchanged"
& "$PSScriptRoot\tools\check.ps1"
if ($LASTEXITCODE -ne 0) { exit 1 }
& "$PSScriptRoot\tools\preview.ps1"
if ($LASTEXITCODE -ne 0) { exit 1 }
& "$PSScriptRoot\designer\check.ps1"
exit $LASTEXITCODE
