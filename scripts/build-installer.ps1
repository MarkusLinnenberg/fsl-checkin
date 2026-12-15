<#
  Baut FSL-Checkin als eigenstaendige Windows-Version und daraus den Installer.

  Voraussetzungen: .NET 8 SDK und Inno Setup 6 (https://jrsoftware.org/isdl.php)
  Aufruf im Projektordner:  powershell -ExecutionPolicy Bypass -File scripts\build-installer.ps1
  Ergebnis:                 artifacts\installer\FSL-Checkin-Setup-<Version>.exe
#>
$ErrorActionPreference = "Stop"

$root    = Split-Path -Parent $PSScriptRoot
$projekt = Join-Path $root "src\FSLCheckin\FSLCheckin.csproj"
$publish = Join-Path $root "artifacts\publish"
$skript  = Join-Path $root "installer\FSL-Checkin.iss"

# Version aus der .csproj lesen (die Versionsnummer steht nur dort)
[xml]$csproj = Get-Content -Path $projekt
$version = @($csproj.Project.PropertyGroup.Version) | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw "Keine <Version> in der .csproj gefunden." }

# Inno Setup suchen (Standard-Installationsorte)
$suchOrdner = @(${env:ProgramFiles(x86)}, $env:ProgramFiles, "$env:LOCALAPPDATA\Programs") | Where-Object { $_ }
$iscc = $suchOrdner |
    ForEach-Object { Get-ChildItem -Path $_ -Directory -Filter "Inno Setup*" -ErrorAction SilentlyContinue } |
    ForEach-Object { Join-Path $_.FullName "ISCC.exe" } |
    Where-Object { Test-Path $_ } |
    Select-Object -First 1
if (-not $iscc) { throw "Inno Setup wurde nicht gefunden. Bitte installieren: https://jrsoftware.org/isdl.php" }

Write-Host "Version $version - baue Programm ..." -ForegroundColor Cyan
if (Test-Path $publish) { Remove-Item -Path $publish -Recurse -Force }
dotnet publish $projekt -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -o $publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish ist fehlgeschlagen." }

Write-Host "Baue Installer ..." -ForegroundColor Cyan
& $iscc "/DAppVersion=$version" $skript
if ($LASTEXITCODE -ne 0) { throw "Inno Setup ist fehlgeschlagen." }

Write-Host ""
Write-Host "Fertig: $root\artifacts\installer\FSL-Checkin-Setup-$version.exe" -ForegroundColor Green