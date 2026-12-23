# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution-wide build configuration and project files first for Docker layer caching
COPY Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/WorkPermit.Domain/WorkPermit.Domain.csproj src/WorkPermit.Domain/
COPY src/WorkPermit.Application/WorkPermit.Application.csproj src/WorkPermit.Application/
COPY src/WorkPermit.Infrastructure/WorkPermit.Infrastructure.csproj src/WorkPermit.Infrastructure/
COPY src/WorkPermit.Web/WorkPermit.Web.csproj src/WorkPermit.Web/

RUN dotnet restore src/WorkPermit.Web/WorkPermit.Web.csproj

# Copy source code and publish release artifacts
COPY src/ src/
RUN dotnet publish src/WorkPermit.Web/WorkPermit.Web.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Install curl (for Dokploy/Docker healthchecks) and OpenLDAP client library (for LDAPS on Linux)
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl ca-certificates \
    && (apt-get install -y --no-install-recommends libldap2 || apt-get install -y --no-install-recommends libldap-2.5-0) \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish ./

# Prepare writable directories for Serilog file logs and ASP.NET Core Data Protection keys
RUN mkdir -p /app/logs /home/app/.aspnet/DataProtection-Keys \
    && chown -R ${APP_UID}:${APP_UID} /app/logs /home/app/.aspnet

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    Database__Provider=PostgreSql \
    Database__MigrateOnStartup=true \
    DOTNET_EnableDiagnostics=0

EXPOSE 8080

USER ${APP_UID}

HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD curl --fail --silent http://127.0.0.1:8080/health || exit 1

ENTRYPOINT ["dotnet", "WorkPermit.Web.dll"]
