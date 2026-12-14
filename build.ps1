# Builds ArabicFont.dll and Install.exe into build\pkg.
# Needs the .NET SDK (for the Roslyn compiler) and Going Medieval installed (reference assemblies).
param([string]$Managed = "C:\Program Files (x86)\Steam\steamapps\common\Going Medieval\Going Medieval_Data\Managed")
$ErrorActionPreference = "Stop"
$sdk = (Get-ChildItem "$env:ProgramFiles\dotnet\sdk" | Sort-Object Name | Select-Object -Last 1).FullName
$csc = Join-Path $sdk "Roslyn\bincore\csc.dll"
$cecil = (Get-ChildItem "$env:USERPROFILE\.nuget\packages\mono.cecil" -Recurse -Filter Mono.Cecil.dll -ErrorAction SilentlyContinue | Where-Object FullName -Match "netstandard2.0" | Select-Object -First 1).FullName
if (-not $cecil) { throw "Mono.Cecil.dll (netstandard2.0) not found. Run: dotnet new console -o tmp; dotnet add tmp package Mono.Cecil" }
$out = Join-Path $PSScriptRoot "build\pkg"; New-Item -ItemType Directory -Force $out | Out-Null
$m = { param($n) "-r:$Managed\$n.dll" }
$base = @("-nologo","-nostdlib") + (@("mscorlib","netstandard","System","System.Core") | ForEach-Object { & $m $_ })
$font = $base + (@("UnityEngine.CoreModule","UnityEngine.UI","UnityEngine.TextRenderingModule","UnityEngine.TextCoreFontEngineModule","UnityEngine.TextCoreTextEngineModule","Unity.TextMeshPro") | ForEach-Object { & $m $_ })
dotnet $csc @font -target:library "-out:$out\ArabicFont.dll" "$PSScriptRoot\src\ArabicFont\ArabicFont.cs"
dotnet $csc @base "-r:$cecil" -target:exe "-out:$out\Install.exe" "$PSScriptRoot\src\Installer\Installer.cs"
Copy-Item $cecil "$out\Mono.Cecil.dll" -Force
Copy-Item "$PSScriptRoot\mod\Arabic Localization Mod" "$out\Arabic Localization Mod" -Recurse -Force
Write-Host "Built: $out"
