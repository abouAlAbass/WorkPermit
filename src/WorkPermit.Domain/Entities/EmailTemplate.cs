using WorkPermit.Domain.Common;

namespace WorkPermit.Domain.Entities;

public sealed class EmailTemplate : AuditableEntity
{
    private EmailTemplate()
    {
    }

    public string Code { get; private set; } = string.Empty;

    public string Language { get; private set; } = "fr";

    public string Name { get; private set; } = string.Empty;

    public string SubjectTemplate { get; private set; } = string.Empty;

    public string HtmlBodyTemplate { get; private set; } = string.Empty;

    public string TextBodyTemplate { get; private set; } = string.Empty;

    public string AllowedVariablesJson { get; private set; } = "[]";

    public bool ContainsSensitiveContent { get; private set; }

    public bool IsSystem { get; private set; }

    public static EmailTemplate Create(
        string code,
        string language,
        string name,
        string subjectTemplate,
        string htmlBodyTemplate,
        string textBodyTemplate,
        string allowedVariablesJson,
        bool containsSensitiveContent,
        bool isSystem = false)
    {
        return new EmailTemplate
        {
            Id = Guid.CreateVersion7(),
            Code = code.Trim(),
            Language = language.Trim().ToLowerInvariant(),
            Name = name.Trim(),
            SubjectTemplate = subjectTemplate,
            HtmlBodyTemplate = htmlBodyTemplate,
            TextBodyTemplate = textBodyTemplate,
            AllowedVariablesJson = allowedVariablesJson,
            ContainsSensitiveContent = containsSensitiveContent,
            IsSystem = isSystem
        };
    }

    public void Update(
        string name,
        string subjectTemplate,
        string htmlBodyTemplate,
        string textBodyTemplate,
        string allowedVariablesJson,
        bool containsSensitiveContent)
    {
        Name = name.Trim();
        SubjectTemplate = subjectTemplate;
        HtmlBodyTemplate = htmlBodyTemplate;
        TextBodyTemplate = textBodyTemplate;
        AllowedVariablesJson = allowedVariablesJson;
        ContainsSensitiveContent = containsSensitiveContent;
    }
}
