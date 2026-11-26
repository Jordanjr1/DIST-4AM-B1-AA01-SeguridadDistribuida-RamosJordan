# Script PowerShell para iniciar los 3 microservicios en paralelo en ventanas independientes y abrir Swagger
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " Iniciando Solución de Microservicios: SeguridadDistribuida" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

$root = $PSScriptRoot

Write-Host "Iniciando 1/3: Notificaciones.Api en https://localhost:7013 | http://localhost:5013..." -ForegroundColor Yellow
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$root\src\Notificaciones.Api'; Write-Host '--- Notificaciones.Api (:7013) ---' -ForegroundColor Green; dotnet run --launch-profile https"

Start-Sleep -Seconds 2

Write-Host "Iniciando 2/3: Usuarios.Api en https://localhost:7012 | http://localhost:5012..." -ForegroundColor Yellow
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$root\src\Usuarios.Api'; Write-Host '--- Usuarios.Api (:7012) ---' -ForegroundColor Green; dotnet run --launch-profile https"

Start-Sleep -Seconds 2

Write-Host "Iniciando 3/3: Auth.Api en https://localhost:7011 | http://localhost:5011..." -ForegroundColor Yellow
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$root\src\Auth.Api'; Write-Host '--- Auth.Api (:7011) ---' -ForegroundColor Green; dotnet run --launch-profile https"

Write-Host "`nEsperando 3 segundos a que los servidores inicialicen para abrir Swagger en tu navegador..." -ForegroundColor Cyan
Start-Sleep -Seconds 3

# Abrir automáticamente las 3 pestañas de Swagger en el navegador predeterminado
Start-Process "https://localhost:7011/swagger"
Start-Process "https://localhost:7012/swagger"
Start-Process "https://localhost:7013/swagger"

Write-Host "`n¡Listo! Los 3 microservicios están corriendo y las interfaces de Swagger se han abierto en tu navegador." -ForegroundColor Green
Write-Host " - Auth.Api:            https://localhost:7011/swagger" -ForegroundColor Cyan
Write-Host " - Usuarios.Api:        https://localhost:7012/swagger" -ForegroundColor Cyan
Write-Host " - Notificaciones.Api:  https://localhost:7013/swagger" -ForegroundColor Cyan
Write-Host "`nTambién puedes probar la interfaz Frontend en: $root\Frontend\index.html" -ForegroundColor White
