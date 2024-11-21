namespace WebApi.WebModels;

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Represents the body of a BadRequest thrown from the ApiController validation.
/// </summary>
internal static class InvalidModelStateResponseFactory
{
    public static ValidationResult GetModelErrors(ActionContext context)
    {
        List<string> prefixedErrors = [];

        foreach (var modelState in context.ModelState)
        {
            var errors = modelState.Value.Errors
                            .Where(m => !string.IsNullOrEmpty(m.ErrorMessage))
                            .Select(m => m.ErrorMessage)
                            .ToArray();

            // Append the generated error(s) for this property
            prefixedErrors.AddRange(errors.Select(error => $"{modelState.Key} - {error}"));
        }

        return new("Bad Request", prefixedErrors.ToArray());
    }
}