using System.Text.Json;
using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.EmailTemplates.Commands.SaveEmailTemplate;

public sealed record SaveEmailTemplateCommand(
    Guid? Id,
    string Code,
    string Language,
    string Name,
    string SubjectTemplate,
    string HtmlBodyTemplate,
    string TextBodyTemplate,
    string AllowedVariablesJson,
    bool ContainsSensitiveContent) : ICommand<Result<Guid>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.EmailTemplatesManage;
}

public sealed class SaveEmailTemplateCommandValidator : AbstractValidator<SaveEmailTemplateCommand>
{
    public SaveEmailTemplateCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64).Matches("^[a-z0-9-]+$");
        RuleFor(x => x.Language).NotEmpty().MaximumLength(10);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.SubjectTemplate).NotEmpty().MaximumLength(500);
        RuleFor(x => x.HtmlBodyTemplate).NotEmpty();
        RuleFor(x => x.TextBodyTemplate).NotEmpty();
        RuleFor(x => x.AllowedVariablesJson)
            .NotEmpty()
            .Must(IsValidJsonStringArray)
            .WithErrorCode("InvalidVariablesJson");
    }

    private static bool IsValidJsonStringArray(string json)
    {
        try
        {
            var parsed = JsonSerializer.Deserialize<string[]>(json);
            return parsed is not null;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}

internal sealed class SaveEmailTemplateCommandHandler(IEmailTemplateWriteService writeService)
    : ICommandHandler<SaveEmailTemplateCommand, Result<Guid>>
{
    public Task<Result<Guid>> HandleAsync(SaveEmailTemplateCommand command, CancellationToken cancellationToken)
    {
        return writeService.SaveAsync(
            command.Id,
            command.Code,
            command.Language,
            command.Name,
            command.SubjectTemplate,
            command.HtmlBodyTemplate,
            command.TextBodyTemplate,
            command.AllowedVariablesJson,
            command.ContainsSensitiveContent,
            cancellationToken);
    }
}
