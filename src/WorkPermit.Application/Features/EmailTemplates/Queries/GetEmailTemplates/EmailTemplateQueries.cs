using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.EmailTemplates.Queries.GetEmailTemplates;

public sealed record GetEmailTemplatesQuery : IQuery<Result<IReadOnlyList<EmailTemplateListItemDto>>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.EmailTemplatesRead;
}

internal sealed class GetEmailTemplatesQueryHandler(IEmailTemplateReadService readService)
    : IQueryHandler<GetEmailTemplatesQuery, Result<IReadOnlyList<EmailTemplateListItemDto>>>
{
    public async Task<Result<IReadOnlyList<EmailTemplateListItemDto>>> HandleAsync(
        GetEmailTemplatesQuery query,
        CancellationToken cancellationToken)
    {
        var items = await readService.GetAllAsync(cancellationToken);
        return Result.Success(items);
    }
}

public sealed record GetEmailTemplateByIdQuery(Guid Id) : IQuery<Result<EmailTemplateDetailDto>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.EmailTemplatesRead;
}

public sealed class GetEmailTemplateByIdQueryValidator : AbstractValidator<GetEmailTemplateByIdQuery>
{
    public GetEmailTemplateByIdQueryValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class GetEmailTemplateByIdQueryHandler(IEmailTemplateReadService readService)
    : IQueryHandler<GetEmailTemplateByIdQuery, Result<EmailTemplateDetailDto>>
{
    public async Task<Result<EmailTemplateDetailDto>> HandleAsync(
        GetEmailTemplateByIdQuery query,
        CancellationToken cancellationToken)
    {
        var template = await readService.GetByIdAsync(query.Id, cancellationToken);
        return template is null
            ? Result.Failure<EmailTemplateDetailDto>(Error.NotFound("EmailTemplate.NotFound", "Email template not found."))
            : Result.Success(template);
    }
}
