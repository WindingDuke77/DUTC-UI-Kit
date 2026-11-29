# Copies kit\DutcScreenKit.cs and AGENTS.md into index.html. The page has to work when it is
# opened straight from a folder, so it carries its own copies. Run this after changing either
# file; check.ps1 (and so verify.ps1) fails while the copies differ.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$page = Join-Path $PSScriptRoot 'index.html'
$html = [IO.File]::ReadAllText($page).Replace("`r`n", "`n")
foreach ($p in @(@('kit', 'kit\DutcScreenKit.cs'), @('agents', 'AGENTS.md'))) {
    $text = [IO.File]::ReadAllText((Join-Path $root $p[1])).Replace("`r`n", "`n").Trim()
    # either of these would end the block early when the browser reads the page
    if ($text.Contains('</script') -or $text.Contains('<!--')) { throw "$($p[1]) contains </script or <!--, which cannot be put inside the page" }
    $open = '<script type="text/plain" id="' + $p[0] + '">'
    $a = $html.IndexOf($open)
    if ($a -lt 0) { throw "index.html: $open not found" }
    $a += $open.Length
    $b = $html.IndexOf('</script>', $a)
    $html = $html.Substring(0, $a) + "`n" + $text + "`n" + $html.Substring($b)
}
[IO.File]::WriteAllText($page, $html)
Write-Output "index.html now carries the current kit and AGENTS.md"
