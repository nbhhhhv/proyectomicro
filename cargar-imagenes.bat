@echo off
REM Ejecutar UNA VEZ en cada equipo nuevo (sin internet). Despues: docker compose up
cd /d "%~dp0"
if not exist imagenes\imagenes.tar (
  echo No existe imagenes\imagenes.tar. Primero ejecuta exportar-imagenes en un equipo con internet.
  pause
  exit /b 1
)
echo Cargando imagenes en Docker (puede tardar unos minutos)...
docker load -i imagenes\imagenes.tar || (echo Fallo la carga. & pause & exit /b 1)
echo.
echo Listo. Ahora ejecuta:  docker compose up
pause
