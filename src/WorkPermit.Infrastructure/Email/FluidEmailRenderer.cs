using System.Text.Encodings.Web;
using Fluid;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;

namespace WorkPermit.Infrastructure.Email;

public sealed class FluidEmailRenderer : IEmailRenderer
{
    private static readonly FluidParser Parser = new();

    public Result<RenderedEmailDto> Render(
        string subjectTemplate,
        string htmlBodyTemplate,
        string textBodyTemplate,
        IReadOnlyCollection<string> allowedVariables,
        IReadOnlyDictionary<string, string> variables)
    {
        var allowedSet = new HashSet<string>(allowedVariables, StringComparer.Ordinal);
        foreach (var key in variables.Keys)
        {
            if (!allowedSet.Contains(key))
            {
                return Result.Failure<RenderedEmailDto>(
                    Error.Validation("Variables", "DisallowedVariable", $"Variable '{key}' is not allowed in this template."));
            }
        }

        if (!Parser.TryParse(subjectTemplate, out var parsedSubject, out var subjectError))
        {
            return Result.Failure<RenderedEmailDto>(
                Error.Validation("SubjectTemplate", "InvalidTemplate", subjectError));
        }

        if (!Parser.TryParse(htmlBodyTemplate, out var parsedHtml, out var htmlError))
        {
            return Result.Failure<RenderedEmailDto>(
                Error.Validation("HtmlBodyTemplate", "InvalidTemplate", htmlError));
        }

        if (!Parser.TryParse(textBodyTemplate, out var parsedText, out var textError))
        {
            return Result.Failure<RenderedEmailDto>(
                Error.Validation("TextBodyTemplate", "InvalidTemplate", textError));
        }

        var context = new TemplateContext();
        foreach (var pair in variables)
        {
            context.SetValue(pair.Key, pair.Value);
        }

        var subject = parsedSubject.Render(context);
        var html = parsedHtml.Render(context, HtmlEncoder.Default);
        var text = parsedText.Render(context);

        return Result.Success(new RenderedEmailDto(subject, html, text));
    }
}
