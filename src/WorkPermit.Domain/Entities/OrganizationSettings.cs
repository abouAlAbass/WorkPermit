using WorkPermit.Domain.Enums;

namespace WorkPermit.Domain.Entities;

public sealed class OrganizationSettings
{
    public const int SingletonId = 1;

    public static readonly IReadOnlyList<BrandColorOption> BrandColors =
    [
        new("indigo", "Indigo", "#3730a3"),
        new("blue", "Ocean Blue", "#1d4ed8"),
        new("teal", "Deep Teal", "#0f766e"),
        new("emerald", "Forest Emerald", "#047857"),
        new("amber", "Warm Amber", "#b45309"),
        new("crimson", "Executive Crimson", "#be123c"),
        new("purple", "Royal Purple", "#6d28d9"),
        new("slate", "Charcoal Slate", "#334155")
    ];

    public int Id { get; private set; } = SingletonId;

    public ThemeMode DefaultTheme { get; private set; } = ThemeMode.Light;

    public string BrandColorKey { get; private set; } = "indigo";

    public DateTime UpdatedAtUtc { get; private set; }

    public Guid? UpdatedByUserId { get; private set; }

    public static OrganizationSettings CreateDefault(DateTime utcNow)
    {
        return new OrganizationSettings
        {
            Id = SingletonId,
            DefaultTheme = ThemeMode.Light,
            BrandColorKey = "indigo",
            UpdatedAtUtc = utcNow
        };
    }

    public void Update(ThemeMode defaultTheme, string brandColorKey, DateTime utcNow, Guid? updatedByUserId)
    {
        DefaultTheme = defaultTheme;
        BrandColorKey = BrandColors.Any(c => c.Key == brandColorKey) ? brandColorKey : "indigo";
        UpdatedAtUtc = utcNow;
        UpdatedByUserId = updatedByUserId;
    }
}

public sealed record BrandColorOption(string Key, string Label, string PreviewHex);
