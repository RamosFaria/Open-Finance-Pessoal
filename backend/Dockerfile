# Stage 1: build e publish com o SDK .NET 10
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/src/OpenFinance.ServiceDefaults/OpenFinance.ServiceDefaults.csproj backend/src/OpenFinance.ServiceDefaults/
COPY backend/src/OpenFinance.Api/OpenFinance.Api.csproj backend/src/OpenFinance.Api/
RUN dotnet restore backend/src/OpenFinance.Api/OpenFinance.Api.csproj

COPY backend/src/OpenFinance.ServiceDefaults/ backend/src/OpenFinance.ServiceDefaults/
COPY backend/src/OpenFinance.Api/ backend/src/OpenFinance.Api/
COPY config/categories.json /src/config/categories.json

RUN dotnet publish backend/src/OpenFinance.Api/OpenFinance.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Stage 2: imagem final enxuta de runtime, executando como usuário não-root ($APP_UID)
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

# Pasta gravável para o banco SQLite (montada como volume no docker-compose.yml)
RUN mkdir -p /data /config && chown $APP_UID:$APP_UID /data /config

COPY --from=build --chown=$APP_UID:$APP_UID /app/publish ./
COPY --from=build --chown=$APP_UID:$APP_UID /src/config/categories.json /config/categories.json

USER $APP_UID

ENV DOTNET_RUNNING_IN_CONTAINER=true \
    ASPNETCORE_ENVIRONMENT=Production \
    CATEGORIES_PATH=/config/categories.json \
    DATA_DIR=/data

EXPOSE 5106

ENTRYPOINT ["dotnet", "OpenFinance.Api.dll"]
