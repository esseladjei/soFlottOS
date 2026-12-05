# Build context: apps/api
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/soFlottOS.Api/soFlottOS.Api.csproj src/soFlottOS.Api/
RUN dotnet restore src/soFlottOS.Api/soFlottOS.Api.csproj

COPY src/soFlottOS.Api/ src/soFlottOS.Api/
RUN dotnet publish src/soFlottOS.Api/soFlottOS.Api.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN apt-get update && apt-get install -y --no-install-recommends curl openjdk-21-jre-headless fonts-dejavu-core \
    && rm -rf /var/lib/apt/lists/*

RUN mkdir -p /opt/billing \
    && curl --fail --location --retry 3 \
       https://github.com/ZUGFeRD/mustangproject/releases/download/core-2.26.0/Mustang-CLI-2.26.0.jar \
       -o /opt/billing/Mustang-CLI-2.26.0.jar \
    && echo "42d7868cb68264874a7b8cab4c3587b03b23ccc7cd72373da917f66758bb9736  /opt/billing/Mustang-CLI-2.26.0.jar" | sha256sum --check

COPY --from=build /app/publish .

# Render injects PORT; default to 10000 (Render's default) when unset.
ENV ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_gcServer=0 \
    PORT=10000
EXPOSE 10000

USER $APP_UID

HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 \
    CMD curl -fs http://localhost:${PORT}/healthz || exit 1

ENTRYPOINT ["/bin/sh", "-c", "export ASPNETCORE_URLS=http://0.0.0.0:${PORT} && exec dotnet soFlottOS.Api.dll"]
