# WorkPermit — Immutable Architecture & Engineering Rules

This document defines the non-negotiable rules for the `WorkPermit` codebase. Verify compliance before completing every phase.

## 1. Language & Localization
- **100% English in code**: project names, folders, files, classes, methods, variables, database tables/columns, routes, comments, log messages, error codes, tests, and commit messages MUST be in English.
- **User-facing text**: French (and future languages) ONLY in `.resx` resource files or database email templates — never hardcoded in C# or Razor files.

## 2. Compiler & Code Quality
- Target framework: `.NET 10` (`net10.0`), C# 14.
- `Nullable` enabled, `TreatWarningsAsErrors` enabled across all projects.
- `async` methods MUST accept and forward `CancellationToken` everywhere.
- Centralized NuGet package management via `Directory.Packages.props`.
- No fake/placeholder code, no `TODO`, no secrets committed to the repository.
- Primary keys: `Guid` generated with `Guid.CreateVersion7()` everywhere (including `ApplicationUser` and `ApplicationRole`).

## 3. Forbidden Dependencies & Licensing
- **Zero commercial licenses**. Report any new dependency and its license before adding it.
- **Strictly forbidden packages** (enforced by architecture tests):
  - `MassTransit`
  - `MediatR`
  - `AutoMapper`
  - `Mapster`
  - `Riok.Mapperly`
  - `FluentAssertions`

## 4. 100% Manual Mapping
- No mapping library (runtime, source generator, or reflection-based helper).
- All conversions between entities, DTOs, commands, and view models MUST be written explicitly by hand (`Select(...)` projections in EF Core queries, explicit static/extension methods like `ToDto()`, `FromCommand()`).
- Handlers NEVER return domain entities — only DTOs (`*Dto`), `Result`, `Result<T>`, identifiers, or simple types.

## 5. Clean Architecture & Vertical Slices
- `WorkPermit.Domain`: zero project or framework dependencies.
- `WorkPermit.Application`: depends ONLY on `WorkPermit.Domain`. Organized by vertical slices (`Features/<Module>/Commands|Queries/<Action>/`).
- `WorkPermit.Infrastructure`: depends on `WorkPermit.Application` and `WorkPermit.Domain`.
- `WorkPermit.Web`: depends on `WorkPermit.Application`, and references `WorkPermit.Infrastructure` ONLY for DI registration at startup.
- `PageModel` classes NEVER depend on `DbContext`, repositories, `UserManager`, `SignInManager`, Infrastructure types, or Domain entities. They call ONLY `IDispatcher`.
- `SignalRNotificationPublisher` lives in `WorkPermit.Web` (not `Infrastructure`).

## 6. CQRS & Pipeline Conventions
- Commands and queries are immutable `record`s suffixed `Command` or `Query`.
- Handlers are `sealed internal` classes suffixed `Handler`.
- Every `Command` and every `Query` with at least one property MUST have exactly one `AbstractValidator<T>` suffixed `Validator`.
- Expected errors use `Result` / `Result<T>` with typed `ErrorCode` (`Validation`, `NotFound`, `Conflict`, `Forbidden`, `Unauthorized`, `Failure`). Exceptions are reserved for unexpected failures.
- Custom `IDispatcher`: NO `dynamic`, NO naive `MethodInfo.Invoke` swallowing stack traces — use cached closed generic wrappers and `ExceptionDispatchInfo`.
- Pipeline order:
  1. Logging (structured JSON with `timestamp`, `level`, `requestType`, `requestName`, `userId`, `correlationId`, `durationMs`, `outcome`, `errors`)
  2. Exception Handling
  3. Authorization (server-side permission check)
  4. Validation (FluentValidation)
  5. Transaction (opt-out: all `ICommand<T>` run in a transaction by default unless marked `INonTransactionalCommand`; commit ONLY on `Result.IsSuccess`, rollback on `Result.IsFailure` or exception; NO external network calls inside open SQL transactions).
- Queries are strictly read-only (`AsNoTracking`) and never depend on write interfaces or call `SaveChangesAsync`.

## 7. Security, UI & Frontend
- Bootstrap 5.3, Bootstrap Icons, htmx (and `@alpinejs/csp` only if needed) served locally from `wwwroot/lib` — ZERO Node.js, ZERO CDN.
- Strict CSP without `unsafe-inline` or `unsafe-eval`; ZERO inline `style="..."` attributes; `<meta name="htmx-config" content='{"includeIndicatorStyles":false}'>`.
- Cookies `HttpOnly`, `Secure`, `SameSite`; antiforgery on all POSTs including htmx.
- Never log passwords, tokens, cookies, or sensitive email bodies. Mask `[Sensitive]` properties.
- Purge `ContainsSensitiveContent` email bodies on `Sent`, `Cancelled`, and terminal `Failed` states. Exclude `AuditLogs` and sensitive properties from `AuditLogInterceptor`.
