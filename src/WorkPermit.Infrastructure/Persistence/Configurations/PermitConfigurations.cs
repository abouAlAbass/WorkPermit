using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkPermit.Domain.Entities;
using WorkPermit.Infrastructure.Identity;

namespace WorkPermit.Infrastructure.Persistence.Configurations;

internal sealed class PermitRequestConfiguration : IEntityTypeConfiguration<PermitRequest>
{
    public void Configure(EntityTypeBuilder<PermitRequest> builder)
    {
        builder.UseTptMappingStrategy();
        builder.ToTable("permits");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(p => p.PermitNumber).HasColumnName("permit_number").HasMaxLength(64).IsRequired();
        builder.Property(p => p.PermitType).HasColumnName("permit_type").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(p => p.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(p => p.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        builder.Property(p => p.WorkDescription).HasColumnName("work_description").HasMaxLength(4000);
        builder.Property(p => p.Location).HasColumnName("location").HasMaxLength(200);
        builder.Property(p => p.DepartmentId).HasColumnName("department_id").IsRequired();
        builder.Property(p => p.RequestorId).HasColumnName("requestor_id").IsRequired();
        builder.Property(p => p.AtexZone).HasColumnName("atex_zone").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(p => p.PlannedStartUtc).HasColumnName("planned_start_utc").IsRequired();
        builder.Property(p => p.PlannedEndUtc).HasColumnName("planned_end_utc").IsRequired();
        builder.Property(p => p.ConcurrencyStamp).HasColumnName("concurrency_stamp").IsConcurrencyToken().IsRequired();

        builder.Property(p => p.SubmittedAtUtc).HasColumnName("submitted_at_utc");
        builder.Property(p => p.ApprovedAtUtc).HasColumnName("approved_at_utc");
        builder.Property(p => p.ApprovedByUserId).HasColumnName("approved_by_user_id");
        builder.Property(p => p.RejectedAtUtc).HasColumnName("rejected_at_utc");
        builder.Property(p => p.RejectedByUserId).HasColumnName("rejected_by_user_id");
        builder.Property(p => p.RejectionReason).HasColumnName("rejection_reason").HasMaxLength(1000);
        builder.Property(p => p.ClosedAtUtc).HasColumnName("closed_at_utc");
        builder.Property(p => p.ClosedByUserId).HasColumnName("closed_by_user_id");

        builder.Property(p => p.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(p => p.CreatedByUserId).HasColumnName("created_by_user_id");
        builder.Property(p => p.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(p => p.UpdatedByUserId).HasColumnName("updated_by_user_id");
        builder.Property(p => p.IsDeleted).HasColumnName("is_deleted").IsRequired();
        builder.Property(p => p.DeletedAtUtc).HasColumnName("deleted_at_utc");
        builder.Property(p => p.DeletedByUserId).HasColumnName("deleted_by_user_id");

        builder.HasIndex(p => p.PermitNumber)
            .IsUnique()
            .HasDatabaseName("ux_permits_permit_number");

        builder.HasIndex(p => new { p.DepartmentId, p.Status, p.PlannedStartUtc })
            .HasDatabaseName("ix_permits_department_status_planned_start");

        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(p => p.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(p => p.RequestorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Certificates)
            .WithOne()
            .HasForeignKey(c => c.PermitId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.AuditLogs)
            .WithOne()
            .HasForeignKey(a => a.PermitId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.Certificates).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(p => p.AuditLogs).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasQueryFilter(p => !p.IsDeleted);
    }
}

internal sealed class PermitCertificateConfiguration : IEntityTypeConfiguration<PermitCertificate>
{
    public void Configure(EntityTypeBuilder<PermitCertificate> builder)
    {
        builder.ToTable("permit_certificates");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(c => c.PermitId).HasColumnName("permit_id").IsRequired();
        builder.Property(c => c.CertificateType).HasColumnName("certificate_type").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(c => c.CertificateNumber).HasColumnName("certificate_number").HasMaxLength(100).IsRequired();
        builder.Property(c => c.IssuedAtUtc).HasColumnName("issued_at_utc").IsRequired();
        builder.Property(c => c.ExpiresAtUtc).HasColumnName("expires_at_utc");
        builder.Property(c => c.IssuerUserId).HasColumnName("issuer_user_id");
        builder.Property(c => c.IsVerified).HasColumnName("is_verified").IsRequired();
        builder.Property(c => c.Notes).HasColumnName("notes").HasMaxLength(1000);

        builder.Property(c => c.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(c => c.CreatedByUserId).HasColumnName("created_by_user_id");
        builder.Property(c => c.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.Property(c => c.UpdatedByUserId).HasColumnName("updated_by_user_id");

        builder.HasIndex(c => new { c.PermitId, c.CertificateType })
            .HasDatabaseName("ix_permit_certificates_permit_type");
    }
}

internal sealed class PermitAuditLogConfiguration : IEntityTypeConfiguration<PermitAuditLog>
{
    public void Configure(EntityTypeBuilder<PermitAuditLog> builder)
    {
        builder.ToTable("permit_audit_logs");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(a => a.PermitId).HasColumnName("permit_id").IsRequired();
        builder.Property(a => a.ActorUserId).HasColumnName("actor_user_id");
        builder.Property(a => a.ActorUserName).HasColumnName("actor_user_name").HasMaxLength(256);
        builder.Property(a => a.Action).HasColumnName("action").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(a => a.FromStatus).HasColumnName("from_status").HasConversion<string>().HasMaxLength(32);
        builder.Property(a => a.ToStatus).HasColumnName("to_status").HasConversion<string>().HasMaxLength(32);
        builder.Property(a => a.Comment).HasColumnName("comment").HasMaxLength(1000);
        builder.Property(a => a.OccurredAtUtc).HasColumnName("occurred_at_utc").IsRequired();

        builder.HasIndex(a => new { a.PermitId, a.OccurredAtUtc })
            .HasDatabaseName("ix_permit_audit_logs_permit_occurred");
    }
}

internal static class TptConfigurationHelpers
{
    public static void ConfigureChildPrimaryKeyColumn<T>(EntityTypeBuilder<T> builder, string tableName)
        where T : PermitRequest
    {
        var table = StoreObjectIdentifier.Table(tableName, null);
        builder.Property(p => p.Id).Metadata.SetColumnName("permit_id", table);
    }
}

internal sealed class HotWorkPermitConfiguration : IEntityTypeConfiguration<HotWorkPermit>
{
    public void Configure(EntityTypeBuilder<HotWorkPermit> builder)
    {
        builder.ToTable("permit_hot_work");
        TptConfigurationHelpers.ConfigureChildPrimaryKeyColumn(builder, "permit_hot_work");

        builder.Property(p => p.IgnitionSource).HasColumnName("ignition_source").HasMaxLength(200);
        builder.Property(p => p.LelReadingPct).HasColumnName("lel_reading_pct").HasPrecision(5, 2);
        builder.Property(p => p.FireWatchUserId).HasColumnName("fire_watch_user_id");
        builder.Property(p => p.PerimeterRadiusMeters).HasColumnName("perimeter_radius_meters").HasPrecision(8, 2);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(p => p.FireWatchUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ColdWorkPermitConfiguration : IEntityTypeConfiguration<ColdWorkPermit>
{
    public void Configure(EntityTypeBuilder<ColdWorkPermit> builder)
    {
        builder.ToTable("permit_cold_work");
        TptConfigurationHelpers.ConfigureChildPrimaryKeyColumn(builder, "permit_cold_work");

        builder.Property(p => p.WorkCategory).HasColumnName("work_category").HasMaxLength(150);
        builder.Property(p => p.HasResidualHydrocarbons).HasColumnName("has_residual_hydrocarbons").IsRequired();
        builder.Property(p => p.ToolingSummary).HasColumnName("tooling_summary").HasMaxLength(500);
    }
}

internal sealed class ConfinedSpacePermitConfiguration : IEntityTypeConfiguration<ConfinedSpacePermit>
{
    public void Configure(EntityTypeBuilder<ConfinedSpacePermit> builder)
    {
        builder.ToTable("permit_confined_space");
        TptConfigurationHelpers.ConfigureChildPrimaryKeyColumn(builder, "permit_confined_space");

        builder.Property(p => p.EquipmentTag).HasColumnName("equipment_tag").HasMaxLength(100);
        builder.Property(p => p.OxygenPct).HasColumnName("oxygen_pct").HasPrecision(5, 2);
        builder.Property(p => p.H2sPpm).HasColumnName("h2s_ppm").HasPrecision(6, 2);
        builder.Property(p => p.StandbyAttendantUserId).HasColumnName("standby_attendant_user_id");
        builder.Property(p => p.RescuePlanRef).HasColumnName("rescue_plan_ref").HasMaxLength(200);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(p => p.StandbyAttendantUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ExcavationPermitConfiguration : IEntityTypeConfiguration<ExcavationPermit>
{
    public void Configure(EntityTypeBuilder<ExcavationPermit> builder)
    {
        builder.ToTable("permit_excavation");
        TptConfigurationHelpers.ConfigureChildPrimaryKeyColumn(builder, "permit_excavation");

        builder.Property(p => p.MaxDepthMeters).HasColumnName("max_depth_meters").HasPrecision(6, 2);
        builder.Property(p => p.UtilityPlansVerified).HasColumnName("utility_plans_verified").IsRequired();
        builder.Property(p => p.ShoringMethod).HasColumnName("shoring_method").HasMaxLength(200);
        builder.Property(p => p.GasTestRequired).HasColumnName("gas_test_required").IsRequired();
    }
}

internal sealed class ElectricalLotoPermitConfiguration : IEntityTypeConfiguration<ElectricalLotoPermit>
{
    public void Configure(EntityTypeBuilder<ElectricalLotoPermit> builder)
    {
        builder.ToTable("permit_electrical_loto");
        TptConfigurationHelpers.ConfigureChildPrimaryKeyColumn(builder, "permit_electrical_loto");

        builder.Property(p => p.VoltageLevel).HasColumnName("voltage_level").HasMaxLength(100);
        builder.Property(p => p.LotoTagCode).HasColumnName("loto_tag_code").HasMaxLength(100);
        builder.Property(p => p.VoltageAbsenceVerified).HasColumnName("voltage_absence_verified").IsRequired();
        builder.Property(p => p.QualificationCode).HasColumnName("qualification_code").HasMaxLength(100);
    }
}

internal sealed class RadiographyPermitConfiguration : IEntityTypeConfiguration<RadiographyPermit>
{
    public void Configure(EntityTypeBuilder<RadiographyPermit> builder)
    {
        builder.ToTable("permit_radiography");
        TptConfigurationHelpers.ConfigureChildPrimaryKeyColumn(builder, "permit_radiography");

        builder.Property(p => p.SourceType).HasColumnName("source_type").HasMaxLength(150);
        builder.Property(p => p.ExclusionRadiusMeters).HasColumnName("exclusion_radius_meters").HasPrecision(8, 2);
        builder.Property(p => p.OffShiftWindow).HasColumnName("off_shift_window").HasMaxLength(150);
        builder.Property(p => p.RadiationOfficerUserId).HasColumnName("radiation_officer_user_id");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(p => p.RadiationOfficerUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
