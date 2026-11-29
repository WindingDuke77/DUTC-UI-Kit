# Compile-checks Programmable Block scripts against YOUR Space Engineers install, the way
# the in-game "Check Code" button does (C# 6, script wrapped in a Program class).
# Errors point at the original script file + line.
#   .\check.ps1                     the scripts listed in ..\pbkit.psd1
#   .\check.ps1 -Config my.psd1     your own script table (see pbkit.psd1 for the shape)
#   .\check.ps1 -Only starter       some of them
#   .\check.ps1 -GenOnly            just write gen\*.cs (used by preview.ps1)
param([string]$Config = "", [string[]]$Only = @(), [switch]$GenOnly)

$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
if ($Config -eq "") { $Config = Join-Path (Split-Path $here) "pbkit.psd1" }
$Config = (Resolve-Path $Config).Path
$base = Split-Path $Config
$cfg = Import-PowerShellDataFile $Config

# The game's DLLs are never copied: they are read from your install. Set $env:SEBin to the
# game's Bin64 folder, or leave it empty and the Steam install is looked up in the registry.
if (-not $env:SEBin) {
    $k = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 244850' -ErrorAction SilentlyContinue
    if ($k -and $k.InstallLocation) { $env:SEBin = Join-Path $k.InstallLocation 'Bin64' }
}
if (-not $env:SEBin -or -not (Test-Path (Join-Path $env:SEBin 'Sandbox.Common.dll'))) {
    Write-Output "Space Engineers not found (looked in '$env:SEBin'). Set the SEBin environment variable to the game's Bin64 folder, for example:"
    Write-Output '  $env:SEBin = "D:\SteamLibrary\steamapps\common\SpaceEngineers\Bin64"'
    exit 2
}

$usings = @"
using Sandbox.Game.EntityComponents;
using Sandbox.ModAPI.Ingame;
using Sandbox.ModAPI.Interfaces;
using SpaceEngineers.Game.ModAPI.Ingame;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using VRage;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ModAPI.Ingame.Utilities;
using VRage.Game.ObjectBuilders.Definitions;
using VRage.Scripting.MemorySafeTypes;
using VRageMath;
"@

# key -> script file (relative to the config file); the key becomes the C# namespace PB_<key>
$gen = Join-Path $here "gen"
New-Item -ItemType Directory -Force $gen | Out-Null
Get-ChildItem $gen -Filter *.cs | Remove-Item -Force
foreach ($k in ($cfg.Scripts.Keys | Sort-Object)) {
    if ($Only.Count -gt 0 -and $Only -notcontains $k) { continue }
    $full = [IO.Path]::GetFullPath([IO.Path]::Combine($base, $cfg.Scripts[$k]))
    if (-not (Test-Path $full)) { Write-Output "Script '$k' not found: $full"; exit 2 }
    $body = [IO.File]::ReadAllText($full)
    $text = "namespace PB_$k {`r`n$usings`r`npublic partial class Program : MyGridProgram {`r`n#line 1 `"$full`"`r`n$body`r`n#line default`r`n}`r`n}`r`n"
    [IO.File]::WriteAllText((Join-Path $gen "PB_$k.cs"), $text)
    Write-Output ("PB_{0,-8} {1}  ({2:n0} of 100,000 chars)" -f $k, (Split-Path $full -Leaf), $body.Length)
}
if ($GenOnly) { exit 0 }

$out = & dotnet build (Join-Path $here "pbcheck.csproj") -nologo -v q -clp:NoSummary 2>&1 | Out-String
$errs = @($out -split "`r?`n" | Where-Object { $_ -match ': error ' } | ForEach-Object { ($_ -replace '\s*\[[^\]]*\.csproj\]$', '').Trim() } | Select-Object -Unique)
if ($LASTEXITCODE -eq 0 -and $errs.Count -eq 0) { Write-Output "COMPILE OK"; exit 0 }
if ($errs.Count -eq 0) { Write-Output $out } else { $errs }
Write-Output "COMPILE FAILED"
exit 1
