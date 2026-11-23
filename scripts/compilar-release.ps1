<#
.SYNOPSIS
    Script maestro portable de compilación y empaquetado para UDES Display Control (v3.8.0).

.DESCRIPTION
    Compila UDES.DisplayControl en modo autocontenido carpeta completa hacia releases/ejecutable/,
    verifica UIAutomationProvider.dll, empaqueta AppPayload.zip e incrusta dicho paquete en
    UDES.DisplayControl.Installer para generar el instalador único en releases/instalador/.

.PARAMETER OpenFolder
    Si se especifica, abre la carpeta releases/instalador/ al finalizar correctamente.
#>
param(
    [switch]$OpenFolder
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression.FileSystem

$RepoRoot = Split-Path -Parent $PSScriptRoot
$MainCsproj = Join-Path $RepoRoot "src\UDES.DisplayControl\UDES.DisplayControl.csproj"
$InstallerCsproj = Join-Path $RepoRoot "src\UDES.DisplayControl.Installer\UDES.DisplayControl.Installer.csproj"
$ReleasesEjecutable = Join-Path $RepoRoot "releases\ejecutable"
$ReleasesInstalador = Join-Path $RepoRoot "releases\instalador"
$AppPayloadZip = Join-Path $RepoRoot "src\UDES.DisplayControl.Installer\AppPayload.zip"
$InstallerExe = Join-Path $ReleasesInstalador "UDES.DisplayControl.Installer.exe"

if (-not (Test-Path -LiteralPath $MainCsproj)) {
    throw "No se encontró el proyecto principal: $MainCsproj"
}
if (-not (Test-Path -LiteralPath $InstallerCsproj)) {
    throw "No se encontró el proyecto instalador: $InstallerCsproj"
}

Write-Host "========================================================================" -ForegroundColor Cyan
Write-Host "  UDES Display Control v3.8.0 — Compilación Portable de Release" -ForegroundColor Cyan
Write-Host "  Raíz del repositorio: $RepoRoot" -ForegroundColor Cyan
Write-Host "========================================================================" -ForegroundColor Cyan

# 1. Detener instancias activas de UDES.DisplayControl y UDES.DisplayControl.Installer
Write-Host "`n[1/6] Deteniendo procesos activos si existen..." -ForegroundColor Yellow
Stop-Process -Name "UDES.DisplayControl" -Force -ErrorAction SilentlyContinue
Stop-Process -Name "UDES.DisplayControl.Installer" -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 500

# 2. Limpiar salidas previas y AppPayload.zip
Write-Host "[2/6] Limpiando salidas previas y AppPayload.zip..." -ForegroundColor Yellow
if (Test-Path -LiteralPath $ReleasesEjecutable) {
    Remove-Item -LiteralPath $ReleasesEjecutable -Recurse -Force
}
if (Test-Path -LiteralPath $ReleasesInstalador) {
    Remove-Item -LiteralPath $ReleasesInstalador -Recurse -Force
}
if (Test-Path -LiteralPath $AppPayloadZip) {
    Remove-Item -LiteralPath $AppPayloadZip -Force
}
New-Item -ItemType Directory -Path $ReleasesEjecutable -Force | Out-Null
New-Item -ItemType Directory -Path $ReleasesInstalador -Force | Out-Null

# 3. Publicar UDES.DisplayControl en modo autocontenido carpeta completa
Write-Host "[3/6] Publicando UDES.DisplayControl (win-x64, carpeta completa autocontenida)..." -ForegroundColor Yellow
& dotnet publish $MainCsproj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:PublishTrimmed=false `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -p:UseSharedCompilation=false `
    -o $ReleasesEjecutable

if ($LASTEXITCODE -ne 0) {
    throw "Error al publicar UDES.DisplayControl (código de salida: $LASTEXITCODE)."
}

# 4. Verificar UIAutomationProvider.dll y empaquetar AppPayload.zip
Write-Host "[4/6] Verificando UIAutomationProvider.dll y generando AppPayload.zip..." -ForegroundColor Yellow
$uiAutomationPath = Join-Path $ReleasesEjecutable "UIAutomationProvider.dll"
if (-not (Test-Path -LiteralPath $uiAutomationPath)) {
    throw "No se encontró UIAutomationProvider.dll en $ReleasesEjecutable. Publicación incompleta."
}

$mainExePath = Join-Path $ReleasesEjecutable "UDES.DisplayControl.exe"
if (-not (Test-Path -LiteralPath $mainExePath)) {
    throw "No se encontró UDES.DisplayControl.exe en $ReleasesEjecutable."
}

[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $ReleasesEjecutable,
    $AppPayloadZip,
    [System.IO.Compression.CompressionLevel]::Optimal,
    $false
)

if (-not (Test-Path -LiteralPath $AppPayloadZip)) {
    throw "No se pudo generar $AppPayloadZip."
}

# 5. Publicar UDES.DisplayControl.Installer en modo archivo único portátil
Write-Host "[5/6] Publicando UDES.DisplayControl.Installer (archivo único portátil)..." -ForegroundColor Yellow
& dotnet publish $InstallerCsproj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:IncludeAllContentForSelfExtract=true `
    -p:PublishTrimmed=false `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -p:UseSharedCompilation=false `
    -o $ReleasesInstalador

if ($LASTEXITCODE -ne 0) {
    throw "Error al publicar UDES.DisplayControl.Installer (código de salida: $LASTEXITCODE)."
}

if (-not (Test-Path -LiteralPath $InstallerExe)) {
    throw "No se generó el ejecutable del instalador en $InstallerExe."
}

# 6. Resumen final
Write-Host "[6/6] Resumen de compilación completada:" -ForegroundColor Green
$zipInfo = Get-Item -LiteralPath $AppPayloadZip
$instInfo = Get-Item -LiteralPath $InstallerExe
$exeFilesCount = (Get-ChildItem -LiteralPath $ReleasesEjecutable -Recurse -File).Count

Write-Host ("  - Ejecutable autocontenido : {0} ({1} archivos)" -f $ReleasesEjecutable, $exeFilesCount)
Write-Host ("  - UIAutomationProvider.dll : Verificado")
Write-Host ("  - AppPayload.zip           : {0} ({1:N2} MB / {2:N0} bytes)" -f $AppPayloadZip, ($zipInfo.Length / 1MB), $zipInfo.Length)
Write-Host ("  - Instalador único         : {0} ({1:N2} MB / {2:N0} bytes)" -f $InstallerExe, ($instInfo.Length / 1MB), $instInfo.Length)

if ($OpenFolder) {
    Start-Process -FilePath "explorer.exe" -ArgumentList $ReleasesInstalador
}
