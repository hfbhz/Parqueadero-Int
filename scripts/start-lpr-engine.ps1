# Inicia el motor LPR (OpenCV + EasyOCR) en http://127.0.0.1:8090
# Ejecutar en una terminal aparte mientras corre la app .NET

$ErrorActionPreference = "Stop"
$EngineDir = Join-Path $PSScriptRoot "..\services\lpr-engine" | Resolve-Path

Write-Host "Motor LPR en: $EngineDir" -ForegroundColor Cyan
Set-Location $EngineDir

function Find-Python {
    foreach ($cmd in @("py", "python", "python3")) {
        try {
            $v = & $cmd -3 -c "import sys; print(sys.version)" 2>$null
            if ($LASTEXITCODE -eq 0 -and $v) { return $cmd }
            $v = & $cmd --version 2>&1
            if ($LASTEXITCODE -eq 0) { return $cmd }
        } catch { }
    }
    return $null
}

$python = Find-Python
if (-not $python) {
    Write-Host "Python no encontrado. Instale Python 3.10+ desde https://www.python.org/downloads/" -ForegroundColor Red
    Write-Host "Marque 'Add python.exe to PATH' durante la instalacion." -ForegroundColor Yellow
    exit 1
}

Write-Host "Usando: $python" -ForegroundColor Green

if (-not (Test-Path ".venv")) {
    Write-Host "Creando entorno virtual..." -ForegroundColor Yellow
    if ($python -eq "py") { & py -3 -m venv .venv } else { & $python -m venv .venv }
}

$activate = Join-Path $EngineDir ".venv\Scripts\Activate.ps1"
if (-not (Test-Path $activate)) {
    Write-Host "No se pudo crear .venv. Ejecute como usuario normal (no requiere admin)." -ForegroundColor Red
    exit 1
}

. $activate
Write-Host "Instalando dependencias (primera vez puede tardar varios minutos)..." -ForegroundColor Yellow
pip install -q -r requirements.txt

Write-Host ""
Write-Host "Motor LPR escuchando en http://127.0.0.1:8090" -ForegroundColor Green
Write-Host "Health: http://127.0.0.1:8090/health" -ForegroundColor DarkGray
Write-Host "Detenga con Ctrl+C" -ForegroundColor DarkGray
Write-Host ""

uvicorn main:app --host 127.0.0.1 --port 8090
