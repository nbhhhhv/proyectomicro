# Repositorio de archivos

Aplicación web para subir, organizar y descargar archivos por carpetas, con usuarios y roles.

- **Backend:** ASP.NET Core (.NET 10) + MySQL 8.4 + JWT
- **Frontend:** React + Vite + Bootstrap, servido con nginx

## Requisitos

Solo [Docker](https://docs.docker.com/get-docker/) con Docker Compose (Docker Desktop en Windows/Mac).

## Uso

Desde la carpeta del proyecto:

```bash
docker compose up
```

La **primera vez** tarda unos minutos porque descarga imágenes y compila (necesita internet).
Las siguientes veces arranca en segundos.

| Servicio                  | URL                              |
| ------------------------- | -------------------------------- |
| Aplicación                | http://localhost:5173            |
| API                       | http://localhost:5000            |
| Documentación de la API   | http://localhost:5000/scalar     |

**Usuario administrador inicial:** `admin@repositorio.local` / `Admin12345!`

Los usuarios que se registran quedan **inactivos** hasta que un administrador los activa
(menú *Usuarios*).

## Comandos útiles

```bash
docker compose up -d --build   # segundo plano y recompilando tras cambiar código
docker compose logs -f api     # ver logs del backend
docker compose down            # detener (los datos quedan en la carpeta data/)
```

## Configuración (opcional)

No hace falta nada para probarlo. Para cambiar contraseñas o el admin inicial:

```bash
cp .env.example .env   # edita los valores y vuelve a ejecutar docker compose up
```

> Importante: cambia `JWT_SECRET` y las contraseñas antes de usarlo fuera de tu equipo.
> La cuenta de administrador solo se crea cuando la base de datos está vacía.

## Todo en la USB

Todo vive dentro de la carpeta del proyecto, así que basta con copiarla o llevarla en la USB:

| Carpeta         | Contenido                                   |
| --------------- | ------------------------------------------- |
| `data/mysql`    | Base de datos                               |
| `data/storage`  | Archivos subidos por los usuarios           |
| `imagenes/`     | Imágenes de Docker para usar sin internet   |

**Uso sin internet (opcional, recomendado para la USB):**

1. En un equipo **con internet**, una sola vez: `exportar-imagenes.bat` (Windows) o `./exportar-imagenes.sh` (Linux/Mac).
   Genera `imagenes/imagenes.tar` (~1 GB).
2. En cada equipo nuevo (con Docker instalado), una sola vez: `cargar-imagenes.bat` o `./cargar-imagenes.sh`.
3. Desde entonces: `docker compose up`.

Las imágenes solo sirven en equipos con la misma arquitectura de CPU (Intel/AMD con Intel/AMD,
Apple Silicon/ARM con ARM).

**Importante:**
- Ejecuta `docker compose down` **antes de desconectar la USB**; si no, la base de datos puede dañarse.
- Formatea la USB como **NTFS o exFAT** si la usarás en Windows/Mac. En Linux nativo, MySQL necesita
  un sistema de archivos con permisos (ext4); en FAT32/exFAT puede fallar al arrancar.
- Una USB es más lenta que un disco; la base de datos funciona, pero con menos velocidad.
- Para empezar de cero, detén todo y borra el contenido de `data/mysql` y `data/storage`.

## Desarrollo sin Docker (opcional)

- Backend: `cd MicroserviciosProyectoApi && dotnet run` (necesita MySQL y ajustar `appsettings.json`)
- Frontend: `cd MicroserviciosProyectoApp && npm install && npm run dev`
  (usa `VITE_API_URL` de `MicroserviciosProyectoApp/.env`)
