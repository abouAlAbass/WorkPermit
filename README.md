# WorkPermit

Production-ready enterprise web application foundation built with **.NET 10 (C# 14)**, **ASP.NET Core Razor Pages**, **Clean Architecture**, **CQRS** (custom dispatcher, zero MediatR/MassTransit), **100% manual mapping**, **Bootstrap 5.3**, and **SQL Server**.

## Architecture

```text
src/
  WorkPermit.Domain          Entities, value objects, Result/Error, Permissions (zero dependencies)
  WorkPermit.Application     Vertical slices (Features/), custom IDispatcher, 5-stage pipeline, FluentValidation
  WorkPermit.Infrastructure  EF Core 10, ASP.NET Core Identity, LDAPS AD, Outbox Email (MailKit + Fluid), Serilog JSON
  WorkPermit.Web             Razor Pages, Bootstrap 5.3 UI & themes, SignalR NotificationHub, strict CSP
tests/
  WorkPermit.Domain.Tests
  WorkPermit.Application.Tests
  WorkPermit.Architecture.Tests
  WorkPermit.Integration.Tests
```

See [AGENTS.md](AGENTS.md) for the complete list of immutable architecture rules enforced by `WorkPermit.Architecture.Tests`.

## Local Frontend Assets (Zero CDN, Zero Node.js)

All frontend assets are served locally from `src/WorkPermit.Web/wwwroot/lib`:

| Library | Exact Version | License |
|---|---|---|
| Bootstrap | `5.3.3` | MIT |
| Bootstrap Icons | `1.11.3` | MIT |
| htmx | `2.0.4` | BSD-2-Clause |
| `@microsoft/signalr` | `8.0.7` | MIT |

## Quick Start (Local Mode — No Active Directory Required)

1. **Start SQL Server and Mailpit**:
   ```bash
   docker compose up -d
   ```
   - SQL Server: `localhost:1433`
   - Mailpit SMTP: `localhost:1025`
   - Mailpit Web UI: `http://localhost:8025`

2. **Configure secrets (never commit passwords)**:
   ```bash
   dotnet user-secrets --project src/WorkPermit.Web set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=WorkPermit;User Id=sa;Password=WorkPermit_Dev_2026!;TrustServerCertificate=True;"
   dotnet user-secrets --project src/WorkPermit.Web set "Authentication:SeedAdmin:Email" "admin@workpermit.local"
   dotnet user-secrets --project src/WorkPermit.Web set "Authentication:SeedAdmin:Password" "ChangeMe_Strong_2026!"
   dotnet user-secrets --project src/WorkPermit.Web set "Database:SeedOnStartup" "true"
   ```

3. **Apply EF Core migrations and run**:
   - SQL Server (default, `Database:Provider = "SqlServer"`):
     ```bash
     dotnet ef database update --context ApplicationDbContext --project src/WorkPermit.Infrastructure --startup-project src/WorkPermit.Web
     ```
   - PostgreSQL (`Database:Provider = "PostgreSql"`, preconfigured for local testing in `src/WorkPermit.Web/appsettings.Development.json` against `my-postgres` on `localhost:5432` / `work_permit_db`):
     ```bash
     ASPNETCORE_ENVIRONMENT=Development dotnet ef database update --context PostgreSqlApplicationDbContext --project src/WorkPermit.Infrastructure --startup-project src/WorkPermit.Web
     ```
   - Run the application:
     ```bash
     dotnet run --project src/WorkPermit.Web
     ```
   The initial administrator account is created with `MustChangePassword = true`.

## Authentication Modes

Configured via `Authentication:Mode`:

- **`Local`** (default): ASP.NET Core Identity accounts only. Starts and runs without any Active Directory server.
- **`ActiveDirectory`**: LDAPS authentication via `System.DirectoryServices.Protocols`, automatic local profile provisioning on first sign-in, and AD group-to-role mapping (`ActiveDirectory:GroupRoleMappings`). Local password reset is disabled with an explicit message.
- **`Hybrid`**: Active Directory authentication with local fallback (e.g., emergency local Administrator account).

### Linux / Docker Prerequisite for LDAPS

`System.DirectoryServices.Protocols` on Linux requires the native OpenLDAP client library (`libldap`):

```dockerfile
RUN apt-get update && apt-get install -y --no-install-recommends libldap-2.5-0 && rm -rf /var/lib/apt/lists/*
```

## Build & Tests

```bash
dotnet build WorkPermit.slnx
dotnet test WorkPermit.slnx
```

Integration tests use `WebApplicationFactory` and `Testcontainers.MsSql` (requires a running Docker daemon).

## Documentation

- [Adding a New Feature](docs/adding-a-feature.md)
- [Immutable Architecture Rules](AGENTS.md)
