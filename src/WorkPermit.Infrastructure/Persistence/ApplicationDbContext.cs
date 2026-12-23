using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Entities;
using WorkPermit.Infrastructure.Identity;

namespace WorkPermit.Infrastructure.Persistence;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>, IUnitOfWork
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected ApplicationDbContext(DbContextOptions options)
        : base(options)
    {
    }
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();

    public DbSet<EmailOutboxMessage> EmailOutboxMessages => Set<EmailOutboxMessage>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<OrganizationSettings> OrganizationSettings => Set<OrganizationSettings>();

    public DbSet<PermitRequest> Permits => Set<PermitRequest>();

    public DbSet<HotWorkPermit> HotWorkPermits => Set<HotWorkPermit>();

    public DbSet<ColdWorkPermit> ColdWorkPermits => Set<ColdWorkPermit>();

    public DbSet<ConfinedSpacePermit> ConfinedSpacePermits => Set<ConfinedSpacePermit>();

    public DbSet<ExcavationPermit> ExcavationPermits => Set<ExcavationPermit>();

    public DbSet<ElectricalLotoPermit> ElectricalLotoPermits => Set<ElectricalLotoPermit>();

    public DbSet<RadiographyPermit> RadiographyPermits => Set<RadiographyPermit>();

    public DbSet<PermitCertificate> PermitCertificates => Set<PermitCertificate>();

    public DbSet<PermitAuditLog> PermitAuditLogs => Set<PermitAuditLog>();

    public Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        var strategy = Database.CreateExecutionStrategy();
        var attempt = 0;

        return strategy.ExecuteAsync(
            state: operation,
            operation: async (context, op, ct) =>
            {
                if (attempt++ > 0)
                {
                    context.ChangeTracker.Clear();
                }

                return await op(ct);
            },
            verifySucceeded: null,
            cancellationToken: cancellationToken);
    }

    public async Task<ITransactionScope> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        return new EfTransactionScope(transaction);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>().ToTable("Users");
        builder.Entity<ApplicationRole>().ToTable("Roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");

        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        var isPostgreSql = Database.IsNpgsql();

        builder.Entity<ApplicationUser>()
            .HasIndex(u => u.ExternalSubjectId)
            .IsUnique()
            .HasFilter(isPostgreSql ? "\"ExternalSubjectId\" IS NOT NULL" : "[ExternalSubjectId] IS NOT NULL");

        builder.Entity<Department>()
            .HasIndex(d => d.Code)
            .IsUnique()
            .HasFilter(isPostgreSql ? "\"IsDeleted\" = false" : "[IsDeleted] = 0");

        if (isPostgreSql)
        {
            builder.Entity<PermitRequest>()
                .Property<uint>("xmin")
                .IsRowVersion();
        }
        else
        {
            builder.Entity<PermitRequest>()
                .Property<byte[]>("row_version")
                .HasColumnName("row_version")
                .IsRowVersion();
        }
    }

    private sealed class EfTransactionScope(IDbContextTransaction transaction) : ITransactionScope
    {
        public Task CommitAsync(CancellationToken cancellationToken)
            => transaction.CommitAsync(cancellationToken);

        public Task RollbackAsync(CancellationToken cancellationToken)
            => transaction.RollbackAsync(cancellationToken);

        public ValueTask DisposeAsync()
            => transaction.DisposeAsync();
    }
}
