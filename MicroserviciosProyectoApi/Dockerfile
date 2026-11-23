# Cambia DOTNET_VERSION si tu Proyecto.csproj usa otro target (p. ej. 9.0)
ARG DOTNET_VERSION=10.0

FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
WORKDIR /src
COPY *.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION}
WORKDIR /app
COPY --from=build /out .

ENV ASPNETCORE_URLS=http://+:8080
ENV Storage__Path=/app/storage

# Carpeta de archivos subidos (se monta como volumen). El usuario "app" ya existe en la imagen.
RUN mkdir -p /app/storage && chown -R app:app /app/storage
USER app

EXPOSE 8080
ENTRYPOINT ["dotnet", "Proyecto.dll"]
