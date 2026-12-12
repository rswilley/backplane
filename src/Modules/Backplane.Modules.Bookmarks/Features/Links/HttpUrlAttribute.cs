using System.ComponentModel.DataAnnotations;

namespace Backplane.Modules.Bookmarks.Features.Links;

/// <summary>Accepts only absolute http or https URLs, so a bookmark can't be a <c>javascript:</c> link.</summary>
[AttributeUsage(AttributeTargets.Property)]
internal sealed class HttpUrlAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        value is string text
        && Uri.TryCreate(text, UriKind.Absolute, out var uri)
        && uri.Scheme is "http" or "https";

    public override string FormatErrorMessage(string name) => $"The {name} field must be an absolute http or https URL.";
}
