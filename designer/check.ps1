# Checks the designer page (verify.ps1 runs this):
#   1. it carries kit\DutcScreenKit.cs and AGENTS.md unchanged
#   2. its own self-tests pass (index.html#selftest, run in headless Microsoft Edge)
#   3. the scripts it writes for three test designs compile against the game and draw
# The scripts and their pictures land in designer\out.
$ErrorActionPreference = 'Stop'
$d = $PSScriptRoot
$root = Split-Path $d

$html = [IO.File]::ReadAllText((Join-Path $d 'index.html')).Replace("`r`n", "`n")
foreach ($f in 'kit\DutcScreenKit.cs', 'AGENTS.md') {
    $text = [IO.File]::ReadAllText((Join-Path $root $f)).Replace("`r`n", "`n").Trim()
    if (-not $html.Contains($text)) { Write-Output "FAIL: designer\index.html does not carry $f unchanged. Run designer\sync.ps1"; exit 1 }
}
Write-Output "designer carries the kit and AGENTS.md unchanged"

$edge = @("${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { Write-Output "Microsoft Edge not found. It runs the designer page for this check."; exit 2 }

$out = Join-Path $d 'out'
New-Item -ItemType Directory -Force $out | Out-Null
Get-ChildItem $out -File | Remove-Item -Force
$dom = Join-Path $out 'selftest.dom.html'
$url = 'file:///' + (Join-Path $d 'index.html').Replace('\', '/').Replace(' ', '%20') + '#selftest'
# one quoted string: Start-Process does not quote list items, so paths with spaces would split
$argv = '--headless=new --disable-gpu --virtual-time-budget=5000 "--user-data-dir={0}" --dump-dom "{1}"' -f (Join-Path $env:TEMP 'uikit_edgeprof'), $url
Start-Process -FilePath $edge -ArgumentList $argv -Wait -WindowStyle Hidden -RedirectStandardOutput $dom

$m = [regex]::Match([IO.File]::ReadAllText($dom), '(?s)<pre id="selftest">(.*?)</pre>')
if (-not $m.Success) { Write-Output "FAIL: the page gave no self-test result (a script error? open designer\index.html#selftest and look at the console)"; exit 1 }
$r = [Net.WebUtility]::HtmlDecode($m.Groups[1].Value) | ConvertFrom-Json
if (@($r.errors).Count -gt 0) { $r.errors | ForEach-Object { "FAIL: $_" }; exit 1 }
if (@($r.designs).Count -eq 0) { Write-Output "FAIL: the self-test wrote no scripts"; exit 1 }
Write-Output ("designer self-tests passed, {0} test designs" -f @($r.designs).Count)

# the scripts the page wrote, checked the same way as any other script
$keys = @()
foreach ($x in $r.designs) {
    [IO.File]::WriteAllText((Join-Path $out "$($x.key).cs"), $x.cs)
    [IO.File]::WriteAllText((Join-Path $out "$($x.key).preview.cs"), $x.preview)
    $keys += "$($x.key) = '$($x.key).cs'"
}
$cfg = Join-Path $out 'pbkit.psd1'
[IO.File]::WriteAllText($cfg, "@{ Scripts = @{ $($keys -join '; ') }; Scenarios = '*.preview.cs' }")
& (Join-Path $root 'tools\check.ps1') -Config $cfg
if ($LASTEXITCODE -ne 0) { exit 1 }
& (Join-Path $root 'tools\preview.ps1') -Config $cfg -Out (Join-Path $out 'png')
exit $LASTEXITCODE
