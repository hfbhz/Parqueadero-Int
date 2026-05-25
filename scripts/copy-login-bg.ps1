# Copia el fondo de Wallpaper Engine al login de la app web.
$src = "c:\Program Files (x86)\Steam\steamapps\workshop\content\431960\3682739600\PixarFiveCars-F_prob4.mp4"
$destDir = Join-Path $PSScriptRoot "..\src\ParqueaderoInteligente.Web\wwwroot\videos"
$dest = Join-Path $destDir "login-bg.mp4"

if (-not (Test-Path $src)) {
    Write-Error "No se encontró el vídeo en: $src"
    exit 1
}

New-Item -ItemType Directory -Force -Path $destDir | Out-Null
Copy-Item -Path $src -Destination $dest -Force
Write-Host "Copiado a $dest ($((Get-Item $dest).Length) bytes)"
