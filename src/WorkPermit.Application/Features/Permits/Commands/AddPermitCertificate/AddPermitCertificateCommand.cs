using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Permits.Commands.AddPermitCertificate;

public sealed record AddPermitCertificateCommand(
    Guid PermitId,
    Guid ConcurrencyStamp,
    PermitCertificateType CertificateType,
    string CertificateNumber,
    DateTime IssuedAtUtc,
    DateTime? ExpiresAtUtc,
    string? Notes)
    : ICommand<Result<Guid>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.PermitsManageCertificates;
}

public sealed class AddPermitCertificateCommandValidator : AbstractValidator<AddPermitCertificateCommand>
{
    public AddPermitCertificateCommandValidator()
    {
        RuleFor(x => x.PermitId).NotEmpty();
        RuleFor(x => x.ConcurrencyStamp).NotEmpty();
        RuleFor(x => x.CertificateType).IsInEnum();
        RuleFor(x => x.CertificateNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Notes).MaximumLength(1000);
        When(x => x.ExpiresAtUtc.HasValue, () =>
        {
            RuleFor(x => x.ExpiresAtUtc!.Value)
                .GreaterThan(x => x.IssuedAtUtc)
                .WithMessage("Certificate expiration date must be after issue date.");
        });
    }
}

internal sealed class AddPermitCertificateCommandHandler(
    IPermitReadService permitReadService,
    IPermitWriteService permitWriteService,
    ICurrentUserService currentUserService)
    : ICommandHandler<AddPermitCertificateCommand, Result<Guid>>
{
    public async Task<Result<Guid>> HandleAsync(
        AddPermitCertificateCommand command,
        CancellationToken cancellationToken)
    {
        if (!currentUserService.UserId.HasValue)
        {
            return Result.Failure<Guid>(Error.Unauthorized());
        }

        var permit = await permitReadService.GetByIdAsync(command.PermitId, cancellationToken);
        if (permit is null)
        {
            return Result.Failure<Guid>(Error.NotFound("Permit.NotFound", "Work permit not found."));
        }

        var scopeCheck = DepartmentScopeGuard.EnsureCanAccessDepartment(currentUserService, permit.DepartmentId);
        if (scopeCheck.IsFailure)
        {
            return Result.Failure<Guid>(scopeCheck.Error);
        }

        return await permitWriteService.AddCertificateAsync(
            command.PermitId,
            command.ConcurrencyStamp,
            command.CertificateType,
            command.CertificateNumber,
            command.IssuedAtUtc,
            command.ExpiresAtUtc,
            command.Notes,
            currentUserService.UserId.Value,
            currentUserService.UserName,
            cancellationToken);
    }
}
