using System.ComponentModel.DataAnnotations;

namespace WorkPermit.Infrastructure.Logging;

public sealed class LoggingOptions
{
    public const string SectionName = "LoggingStorage";

    [Required]
    public string Directory { get; set; } = "logs";

    [Range(1, 365)]
    public int RetainedFileCountLimit { get; set; } = 31;
}
