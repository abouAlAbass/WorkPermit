using Shouldly;
using WorkPermit.Infrastructure.ActiveDirectory;
using Xunit;

namespace WorkPermit.Integration.Tests;

public sealed class ActiveDirectoryHelperTests
{
    [Fact]
    public void EscapeLdapFilterValue_EscapesSpecialRfc4515Characters()
    {
        var input = @"admin*)(|(uid=*\0";
        var escaped = LdapActiveDirectoryAuthenticator.EscapeLdapFilterValue(input);

        escaped.ShouldNotContain("*");
        escaped.ShouldNotContain("(");
        escaped.ShouldNotContain(")");
        escaped.ShouldContain(@"\2a");
        escaped.ShouldContain(@"\28");
        escaped.ShouldContain(@"\29");
        escaped.ShouldContain(@"\5c");
    }

    [Fact]
    public void MapGroupsToRoles_MapsByDnOrCn_AndFallsBackToDefaultRole()
    {
        var mappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["WP-Admins"] = "Administrator",
            ["CN=WP-Reviewers,OU=Groups,DC=corp,DC=local"] = "Reviewer"
        };

        var mapped = LdapActiveDirectoryAuthenticator.MapGroupsToRoles(
            ["CN=WP-Admins,OU=Groups,DC=corp,DC=local", "CN=WP-Reviewers,OU=Groups,DC=corp,DC=local"],
            mappings,
            "User");

        mapped.ShouldBe(["Administrator", "Reviewer"]);

        var fallback = LdapActiveDirectoryAuthenticator.MapGroupsToRoles(
            ["CN=UnrelatedGroup,DC=corp,DC=local"],
            mappings,
            "User");

        fallback.ShouldBe(["User"]);
    }
}
