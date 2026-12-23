using System.ComponentModel.DataAnnotations;

namespace WorkPermit.Infrastructure.Options;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    [Required]
    public string SmtpHost { get; set; } = "localhost";

    [Range(1, 65535)]
    public int SmtpPort { get; set; } = 1025;

    public bool UseSsl { get; set; }

    public string? UserName { get; set; }

    public string? Password { get; set; }

    [Required]
    [EmailAddress]
    public string FromAddress { get; set; } = "no-reply@workpermit.local";

    [Required]
    public string FromName { get; set; } = "WorkPermit";

    [Required]
    public string PublicBaseUrl { get; set; } = "https://localhost:5001";

    [Range(1, 20)]
    public int MaxAttempts { get; set; } = 5;

    [Range(1, 300)]
    public int PollIntervalSeconds { get; set; } = 10;

    [Range(10, 3600)]
    public int LockTimeoutSeconds { get; set; } = 120;

    [Range(1, 100)]
    public int BatchSize { get; set; } = 20;

    public bool EnableBackgroundProcessor { get; set; } = true;
}
