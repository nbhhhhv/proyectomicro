#!/usr/bin/env sh
# Ejecutar UNA VEZ en un equipo CON internet. Guarda las imágenes de Docker en la USB.
set -e
cd "$(dirname "$0")"
echo "Descargando y compilando imágenes..."
docker compose build
docker compose pull db
mkdir -p imagenes
echo "Guardando imágenes en imagenes/imagenes.tar (puede tardar varios minutos)..."
docker save -o imagenes/imagenes.tar mysql:8.4 repo-api:local repo-app:local
echo "Listo. Ahora esta USB puede usarse sin internet."
