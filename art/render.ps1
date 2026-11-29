# Renders the Workshop art for every script in data.js into art\out\<key>\ :
#   thumb.png          720x450    icon: in-game script browser + Workshop tile (the game's own 16:10 size)
#   hero.png           1920x1080  gallery banner
#   card_N_<tag>.png   1280x720   one gallery card per screen
#   .\render.ps1                  everything
#   .\render.ps1 -Only starter    some of them
#   .\render.ps1 -Config my.psd1  script table for the LCD previews (default ..\pbkit.psd1)
#   .\render.ps1 -NoPreview       reuse the LCD images already in art\screens
# Needs Windows with Microsoft Edge (it turns the HTML into PNG) and whatever tools\preview.ps1 needs.
param([string[]]$Only = @(), [string]$Config = "", [switch]$NoPreview)

$ErrorActionPreference = 'Stop'
$a = $PSScriptRoot
$edge = @("${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw "Microsoft Edge not found. It renders the HTML templates to PNG." }
Add-Type -AssemblyName System.Drawing

# data.js: everything from the { after "const P" to the last } is plain JSON
$js = [IO.File]::ReadAllText((Join-Path $a "data.js"))
$from = $js.IndexOf('{', $js.LastIndexOf('const P'))
try { $P = $js.Substring($from, $js.LastIndexOf('}') - $from + 1) | ConvertFrom-Json }
catch { throw "data.js: the part after 'const P =' must be plain JSON (double quotes, no comments inside, no trailing commas). $($_.Exception.Message)" }

# the LCD images in the art are the script's real draw code, drawn with the game's own font
if (-not $NoPreview) {
    $pv = @{ Out = (Join-Path $a "screens") }
    if ($Config -ne "") { $pv.Config = $Config }
    & (Join-Path (Split-Path $a) "tools\preview.ps1") @pv
    if ($LASTEXITCODE -ne 0) { throw "LCD preview render failed" }
}

function RenderOne($html, $hash, $out, $w, $h) {
    if (Test-Path $out) { Remove-Item $out -Force }
    $url = "file:///" + ((Join-Path $a $html) -replace '\\', '/' -replace ' ', '%20') + "#" + $hash
    # one quoted string: Start-Process does not quote list items, so paths with spaces would split
    $argv = '--headless=new --disable-gpu --hide-scrollbars --force-device-scale-factor=1 --window-size={0},{1} --allow-file-access-from-files --virtual-time-budget=2500 "--user-data-dir={2}" "--screenshot={3}" "{4}"' -f `
        $w, $h, (Join-Path $env:TEMP "uikit_edgeprof"), $out, $url
    Start-Process -FilePath $edge -ArgumentList $argv -Wait -WindowStyle Hidden
    if (-not (Test-Path $out)) { throw "render failed: $html#$hash" }
}

function Downscale($src, $dst, $w, $h) {
    $img = [System.Drawing.Image]::FromFile($src)
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $g.CompositingQuality = 'HighQuality'; $g.SmoothingMode = 'HighQuality'
    $attr = New-Object System.Drawing.Imaging.ImageAttributes
    $attr.SetWrapMode([System.Drawing.Drawing2D.WrapMode]::TileFlipXY)
    $g.DrawImage($img, (New-Object System.Drawing.Rectangle 0, 0, $w, $h), 0, 0, $img.Width, $img.Height, 'Pixel', $attr)
    $g.Dispose(); $img.Dispose()
    $bmp.Save($dst, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}

foreach ($k in $P.PSObject.Properties.Name) {
    if ($Only.Count -gt 0 -and $Only -notcontains $k) { continue }
    $d = Join-Path $a "out\$k"
    New-Item -ItemType Directory -Force $d | Out-Null
    Get-ChildItem $d -Filter *.png | Remove-Item -Force

    RenderOne "icon.html" $k "$d\_icon_2x.png" 1440 900
    Downscale "$d\_icon_2x.png" "$d\thumb.png" 720 450
    Remove-Item "$d\_icon_2x.png"

    RenderOne "hero.html" $k "$d\hero.png" 1920 1080
    $screens = @($P.$k.screens)
    for ($i = 0; $i -lt $screens.Count; $i++) {
        $slug = $screens[$i].tag.ToLower() -replace '[^a-z0-9-]'
        RenderOne "card.html" "$k/$i" ("$d\card_{0}_{1}.png" -f ($i + 1), $slug) 1280 720
    }
    Write-Output ("{0}: thumb + hero + {1} cards -> {2}" -f $k, $screens.Count, $d)
}
