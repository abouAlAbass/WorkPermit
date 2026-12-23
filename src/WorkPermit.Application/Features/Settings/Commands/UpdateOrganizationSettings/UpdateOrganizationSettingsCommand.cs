using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Entities;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Settings.Commands.UpdateOrganizationSettings;

public sealed record UpdateOrganizationSettingsCommand(
    ThemeMode DefaultTheme,
    string BrandColorKey) : ICommand<Result<OrganizationSettingsDto>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.SettingsManage;
}

public sealed class UpdateOrganizationSettingsCommandValidator
    : AbstractValidator<UpdateOrganizationSettingsCommand>
{
    private static readonly HashSet<string> AllowedBrandColors =
        OrganizationSettings.BrandColors.Select(c => c.Key).ToHashSet(StringComparer.Ordinal);

    public UpdateOrganizationSettingsCommandValidator()
    {
        RuleFor(x => x.DefaultTheme).IsInEnum();
        RuleFor(x => x.BrandColorKey)
            .NotEmpty()
            .Must(key => AllowedBrandColors.Contains(key))
            .WithErrorCode("InvalidBrandColor");
    }
}

internal sealed class UpdateOrganizationSettingsCommandHandler(
    IOrganizationSettingsWriteService writeService,
    ICurrentUserService currentUserService)
    : ICommandHandler<UpdateOrganizationSettingsCommand, Result<OrganizationSettingsDto>>
{
    public async Task<Result<OrganizationSettingsDto>> HandleAsync(
        UpdateOrganizationSettingsCommand command,
        CancellationToken cancellationToken)
    {
        var dto = await writeService.UpdateAsync(
            command.DefaultTheme,
            command.BrandColorKey,
            currentUserService.UserId,
            cancellationToken);

        return Result.Success(dto);
    }
}
