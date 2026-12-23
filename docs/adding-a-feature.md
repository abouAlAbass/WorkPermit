# Adding a New Feature (Vertical Slice Guide)

Follow these steps to add a new module or action while complying with all architecture tests.

## 1. Define Domain Entity & Permissions (if needed)

- Add the entity in `src/WorkPermit.Domain/Entities/` inheriting from `Entity`, `AuditableEntity`, or `SoftDeletableEntity`.
- Use `Guid.CreateVersion7()` for primary keys.
- Add permission constants in `src/WorkPermit.Domain/Security/Permissions.cs` and include them in `Permissions.All`.

## 2. Create the Vertical Slice in `WorkPermit.Application`

Create a folder under `src/WorkPermit.Application/Features/<Module>/Commands/<Action>/` (or `Queries/<Action>/`):

1. **Request (`record`)**:
   - Suffix `Command` implementing `ICommand<Result>` or `ICommand<Result<TDto>>`.
   - Or suffix `Query` implementing `IQuery<Result<TDto>>`.
   - Implement `IAuthorizedRequest` and specify `RequiredPermission`.
   - Mark commands that make external network calls (LDAPS/SMTP/HTTP) with `INonTransactionalCommand` so they never hold an open SQL transaction.
   - Decorate sensitive properties (passwords, tokens) with `[property: Sensitive]`.
2. **Validator (`AbstractValidator<T>`)**:
   - Mandatory for every `Command` and every `Query` with at least one property.
   - Suffix `Validator`.
3. **Handler (`sealed internal`)**:
   - Suffix `Handler`.
   - Return only `Result`, `Result<TDto>`, primitives, or identifiers — **never** a Domain entity.
   - Query handlers must depend only on read interfaces (`AsNoTracking`) and never on write interfaces or `IUnitOfWork`.

## 3. Implement Persistence / Services in `WorkPermit.Infrastructure`

- Add EF Core `IEntityTypeConfiguration<T>` in `Persistence/Configurations/`.
- Implement read/write interfaces using **100% manual `Select(...)` projections** and explicit mapping methods.
- Register services in `WorkPermit.Infrastructure/DependencyInjection.cs`.
- Create an EF Core migration:
  ```bash
  dotnet ef migrations add <MigrationName> --project src/WorkPermit.Infrastructure --startup-project src/WorkPermit.Web --output-dir Persistence/Migrations
  ```

## 4. Add Razor Page in `WorkPermit.Web`

- Inject `IDispatcher` (never `DbContext`, `UserManager`, `SignInManager`, or Infrastructure types).
- Map validation failures to `ModelState` using `ModelState.AddResultErrors(result.Error, nameof(Input))`.
- Put all user-facing French text in `Resources/SharedResources.fr.resx`.
- Avoid inline `style="..."` and inline `<script>` (strict CSP).

## 5. Add Tests & Verify

- Add unit tests in `WorkPermit.Domain.Tests` and `WorkPermit.Application.Tests`.
- Run `dotnet build WorkPermit.slnx && dotnet test WorkPermit.slnx` to verify compiler warnings (`TreatWarningsAsErrors`) and `WorkPermit.Architecture.Tests`.
