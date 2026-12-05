# syntax=docker/dockerfile:1
# Imagen de la API. Contexto de build: backend/
#   docker build -f backend/OrderFlow.API/Dockerfile -t orderflow-api backend
# La misma imagen corre la API y el paso de migraciones: docker run orderflow-api migrate [--seed]

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Primero solo los .csproj: la restauración queda en caché mientras no cambien las dependencias
COPY OrderFlow.Domain/OrderFlow.Domain.csproj OrderFlow.Domain/
COPY OrderFlow.Application/OrderFlow.Application.csproj OrderFlow.Application/
COPY OrderFlow.Infrastructure/OrderFlow.Infrastructure.csproj OrderFlow.Infrastructure/
COPY OrderFlow.API/OrderFlow.API.csproj OrderFlow.API/
RUN dotnet restore OrderFlow.API/OrderFlow.API.csproj

COPY OrderFlow.Domain/ OrderFlow.Domain/
COPY OrderFlow.Application/ OrderFlow.Application/
COPY OrderFlow.Infrastructure/ OrderFlow.Infrastructure/
COPY OrderFlow.API/ OrderFlow.API/
RUN dotnet publish OrderFlow.API/OrderFlow.API.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# Ubuntu chiseled: sin shell ni gestor de paquetes y sin root (usuario app, UID 1654).
# La variante "extra" incluye ICU y tzdata: los mensajes de validación se fuerzan a
# CultureInfo("es"), que en modo de globalización invariante no existe.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    ForwardedHeaders__Enabled=true

COPY --from=build /app .

EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "OrderFlow.API.dll"]
