@echo off
REM Ejecutar UNA VEZ en un equipo CON internet. Guarda las imagenes de Docker en la USB.
cd /d "%~dp0"
echo Descargando y compilando imagenes...
docker compose build || goto :error
docker compose pull db || goto :error
if not exist imagenes mkdir imagenes
echo Guardando imagenes en imagenes\imagenes.tar (puede tardar varios minutos)...
docker save -o imagenes\imagenes.tar mysql:8.4 repo-api:local repo-app:local || goto :error
echo.
echo Listo. Ahora esta USB puede usarse sin internet.
pause
exit /b 0
:error
echo.
echo Algo fallo. Revisa que Docker Desktop este abierto y que haya internet.
pause
exit /b 1
