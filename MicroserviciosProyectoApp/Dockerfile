# ---------- Etapa 1: compilar el frontend con Vite ----------
FROM node:24-alpine AS build
WORKDIR /app

COPY package.json package-lock.json* ./
RUN npm install --no-audit --no-fund

COPY . .

# Vacío = el navegador llama a /api en el mismo origen y nginx lo reenvía al backend.
# Para apuntar a otra API: docker compose build --build-arg VITE_API_URL=http://mi-servidor:5000
ARG VITE_API_URL=""
ENV VITE_API_URL=$VITE_API_URL
RUN npm run build

# ---------- Etapa 2: servir con nginx ----------
FROM nginx:alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
