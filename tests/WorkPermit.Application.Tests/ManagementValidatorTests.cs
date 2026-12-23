using Shouldly;
using WorkPermit.Application.Features.Auth.Commands.UpdateUserTheme;
using WorkPermit.Application.Features.Departments.Commands.ManageDepartments;
using WorkPermit.Application.Features.Roles.Commands.ManageRoles;
using WorkPermit.Application.Features.Settings.Commands.UpdateOrganizationSettings;
using WorkPermit.Application.Features.Users.Queries.GetUsers;
using WorkPermit.Domain.Enums;
using Xunit;
using AppSortDirection = WorkPermit.Application.Common.Models.SortDirection;

namespace WorkPermit.Application.Tests;

public sealed class ManagementValidatorTests
{
    [Fact]
    public void GetUsersQueryValidator_RejectsInvalidPageAndSortField()
    {
        var validator = new GetUsersQueryValidator();

        var invalid = validator.Validate(new GetUsersQuery(null, null, null, null, "DropTable", AppSortDirection.Ascending, 0, 500));
        invalid.IsValid.ShouldBeFalse();
        invalid.Errors.ShouldContain(e => e.PropertyName == nameof(GetUsersQuery.Page));
        invalid.Errors.ShouldContain(e => e.PropertyName == nameof(GetUsersQuery.PageSize));
        invalid.Errors.ShouldContain(e => e.PropertyName == nameof(GetUsersQuery.SortBy));

        var valid = validator.Validate(new GetUsersQuery("alice", true, null, null, "Email", AppSortDirection.Descending, 1, 25));
        valid.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void CreateDepartmentCommandValidator_EnforcesCodeFormat()
    {
        var validator = new CreateDepartmentCommandValidator();

        validator.Validate(new CreateDepartmentCommand("IT-OPS_01", "IT Operations", null, null, null)).IsValid.ShouldBeTrue();
        validator.Validate(new CreateDepartmentCommand("BAD CODE!", "Invalid", null, null, null)).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void CreateRoleCommandValidator_RejectsUnknownPermissions()
    {
        var validator = new CreateRoleCommandValidator();

        validator.Validate(new CreateRoleCommand("Auditor", null, ["Logs.Read", "AuditLogs.Read"])).IsValid.ShouldBeTrue();
        validator.Validate(new CreateRoleCommand("Hacker", null, ["Fake.Permission"])).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData(ThemeMode.System)]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    [InlineData(ThemeMode.CorporateBlue)]
    [InlineData(ThemeMode.EmeraldSlate)]
    [InlineData(ThemeMode.Claude)]
    [InlineData(ThemeMode.Sap)]
    public void ThemeValidators_AcceptAllSupportedThemes(ThemeMode theme)
    {
        var userThemeValidator = new UpdateUserThemeCommandValidator();
        userThemeValidator.Validate(new UpdateUserThemeCommand(theme)).IsValid.ShouldBeTrue();

        var orgSettingsValidator = new UpdateOrganizationSettingsCommandValidator();
        orgSettingsValidator.Validate(new UpdateOrganizationSettingsCommand(theme, "indigo")).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void ThemeValidators_RejectUnknownThemeValue()
    {
        var invalidTheme = (ThemeMode)999;

        var userThemeValidator = new UpdateUserThemeCommandValidator();
        userThemeValidator.Validate(new UpdateUserThemeCommand(invalidTheme)).IsValid.ShouldBeFalse();

        var orgSettingsValidator = new UpdateOrganizationSettingsCommandValidator();
        orgSettingsValidator.Validate(new UpdateOrganizationSettingsCommand(invalidTheme, "indigo")).IsValid.ShouldBeFalse();
    }
}
