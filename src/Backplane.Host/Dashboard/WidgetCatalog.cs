using System.Reflection;
using Backplane.Abstractions;

namespace Backplane.Host.Dashboard;

/// <summary>The widgets of the registered modules. Only those modules' own assemblies are scanned.</summary>
internal sealed class WidgetCatalog
{
    private readonly Dictionary<string, WidgetRegistration> _widgets;

    private WidgetCatalog(Dictionary<string, WidgetRegistration> widgets) => _widgets = widgets;

    public IReadOnlyCollection<WidgetRegistration> Widgets => _widgets.Values;

    public bool TryGet(string type, out WidgetRegistration registration) => _widgets.TryGetValue(type, out registration!);

    public static WidgetCatalog Create(IEnumerable<IDashboardModule> modules, Func<Assembly, IEnumerable<Type>>? typesOf = null)
    {
        typesOf ??= assembly => assembly.GetExportedTypes();
        var errors = new List<string>();
        var moduleList = modules.ToList();

        foreach (var group in moduleList.GroupBy(m => m.Id, StringComparer.Ordinal).Where(g => g.Count() > 1))
        {
            errors.Add($"Modules {string.Join(" and ", group.Select(m => m.GetType().FullName))} share the id '{group.Key}'.");
        }

        var widgets = new Dictionary<string, WidgetRegistration>(StringComparer.OrdinalIgnoreCase);
        foreach (var assembly in moduleList.Select(m => m.GetType().Assembly).Distinct())
        {
            foreach (var registration in Scan(typesOf(assembly), errors))
            {
                if (widgets.TryGetValue(registration.Type, out var existing))
                {
                    errors.Add($"Widgets {existing.Component.FullName} and {registration.Component.FullName} share the type '{registration.Type}'.");
                }
                else
                {
                    widgets[registration.Type] = registration;
                }
            }
        }

        return errors.Count > 0 ? throw new DashboardConfigurationException(errors) : new WidgetCatalog(widgets);
    }

    private static IEnumerable<WidgetRegistration> Scan(IEnumerable<Type> types, List<string> errors)
    {
        foreach (var component in types)
        {
            var attribute = component.GetCustomAttribute<WidgetAttribute>(inherit: false);
            if (attribute is null)
            {
                continue;
            }

            var settingsType = FindSettingsType(component);
            if (settingsType is null || component.IsAbstract)
            {
                errors.Add($"{component.FullName} has [Widget(\"{attribute.Type}\")] but is not a concrete DashboardWidget<TSettings>.");
                continue;
            }

            yield return new WidgetRegistration(attribute.Type, component, settingsType);
        }
    }

    private static Type? FindSettingsType(Type component)
    {
        for (var type = component.BaseType; type is not null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(DashboardWidget<>))
            {
                return type.GetGenericArguments()[0];
            }
        }

        return null;
    }
}
