using System.ComponentModel.DataAnnotations;

namespace WorkPermit.Infrastructure.Options;

public sealed class ActiveDirectoryOptions
{
    public const string SectionName = "ActiveDirectory";

    public string Host { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; } = 636;

    public bool UseSsl { get; set; } = true;

    public string Domain { get; set; } = string.Empty;

    public string BaseDn { get; set; } = string.Empty;

    [Range(1, 120)]
    public int TimeoutSeconds { get; set; } = 10;

    public string DefaultRole { get; set; } = "User";

    public Dictionary<string, string> GroupRoleMappings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
