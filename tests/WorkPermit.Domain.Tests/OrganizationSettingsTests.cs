using Shouldly;
using WorkPermit.Domain.Entities;
using WorkPermit.Domain.Enums;
using Xunit;

namespace WorkPermit.Domain.Tests;

public sealed class OrganizationSettingsTests
{
    [Fact]
    public void CreateDefault_UsesSapTheme()
    {
        var settings = OrganizationSettings.CreateDefault(DateTime.UtcNow);

        settings.DefaultTheme.ShouldBe(ThemeMode.Sap);
    }
}
