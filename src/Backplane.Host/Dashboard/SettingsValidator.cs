using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace Backplane.Host.Dashboard;

/// <summary>DataAnnotations validation that also walks nested records and lists, which Validator alone does not.</summary>
internal static class SettingsValidator
{
    public static IReadOnlyList<string> Validate(object settings)
    {
        var errors = new List<string>();
        Walk(settings, "", errors);
        return errors;
    }

    private static void Walk(object instance, string path, List<string> errors)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        errors.AddRange(results.Select(r => path.Length == 0 ? r.ErrorMessage ?? "Invalid." : $"{path}: {r.ErrorMessage}"));

        foreach (var property in instance.GetType().GetProperties().Where(p => p.GetIndexParameters().Length == 0))
        {
            var value = property.GetValue(instance);
            var childPath = path.Length == 0 ? property.Name : $"{path}.{property.Name}";
            if (value is IEnumerable items and not string)
            {
                var index = 0;
                foreach (var item in items)
                {
                    WalkChild(item, $"{childPath}[{index++}]", errors);
                }
            }
            else
            {
                WalkChild(value, childPath, errors);
            }
        }
    }

    private static void WalkChild(object? value, string path, List<string> errors)
    {
        if (value is not null && value.GetType() is { IsClass: true } type
            && type.Namespace?.StartsWith("System", StringComparison.Ordinal) != true)
        {
            Walk(value, path, errors);
        }
    }
}
