using Microsoft.AspNetCore.Mvc.ModelBinding;
using WorkPermit.Domain.Common;

namespace WorkPermit.Web.Helpers;

public static class ModelStateExtensions
{
    public static void AddResultErrors(this ModelStateDictionary modelState, Error error, string? prefix = null)
    {
        if (error.ValidationErrors is { Count: > 0 })
        {
            foreach (var validationError in error.ValidationErrors)
            {
                var key = string.IsNullOrWhiteSpace(prefix)
                    ? validationError.Field
                    : $"{prefix}.{validationError.Field}";
                modelState.AddModelError(key, validationError.Message);
            }

            return;
        }

        modelState.AddModelError(string.Empty, error.Message);
    }
}
