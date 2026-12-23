using System.ComponentModel.DataAnnotations;

namespace WorkPermit.Infrastructure.Options;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required]
    public string Provider { get; set; } = DatabaseProviders.SqlServer;

    public bool MigrateOnStartup { get; set; }

    public bool SeedOnStartup { get; set; }
}

public static class DatabaseProviders
{
    public const string SqlServer = "SqlServer";
    public const string PostgreSql = "PostgreSql";
}
