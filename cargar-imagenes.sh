#!/usr/bin/env sh
# Ejecutar UNA VEZ en cada equipo nuevo (sin internet). Después: docker compose up
set -e
cd "$(dirname "$0")"
if [ ! -f imagenes/imagenes.tar ]; then
  echo "No existe imagenes/imagenes.tar. Primero ejecuta ./exportar-imagenes.sh en un equipo con internet."
  exit 1
fi
echo "Cargando imágenes en Docker (puede tardar unos minutos)..."
docker load -i imagenes/imagenes.tar
echo "Listo. Ahora ejecuta:  docker compose up"
