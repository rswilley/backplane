using System.Text.Json;
using System.Text.RegularExpressions;

namespace Backplane.Host.Dashboard;

/// <summary>Reads the dashboard YAML file and checks every page and widget against the registered widgets.</summary>
internal static class DashboardLoader
{
    private static readonly string[] _hostOwnedKeys = ["type", "title", "cache"];
    private static readonly Regex _slugPattern = new("^[a-z0-9-]+$", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public static DashboardDefinition Load(string filePath, WidgetCatalog catalog)
    {
        if (!File.Exists(filePath))
        {
            return new DashboardDefinition(filePath, FileFound: false, []);
        }

        var configuration = new ConfigurationBuilder().AddYamlFile(filePath, optional: false, reloadOnChange: false).Build();
        var errors = new List<string>();
        var pages = new List<PageDefinition>();

        var pageSections = configuration.GetSection("pages").GetChildren().ToList();
        for (var i = 0; i < pageSections.Count; i++)
        {
            var page = LoadPage(pageSections[i], i + 1, catalog, errors);
            var existing = page is null ? null : pages.Find(p => string.Equals(p.Slug, page.Slug, StringComparison.OrdinalIgnoreCase));
            if (existing is not null && page is not null)
            {
                errors.Add($"Pages '{existing.Title}' and '{page.Title}' share the slug '{page.Slug}'.");
            }
            else if (page is not null)
            {
                pages.Add(page);
            }
        }

        return errors.Count > 0 ? throw new DashboardConfigurationException(errors) : new DashboardDefinition(filePath, FileFound: true, pages);
    }

    private static PageDefinition? LoadPage(IConfigurationSection section, int number, WidgetCatalog catalog, List<string> errors)
    {
        var title = section["title"];
        if (string.IsNullOrWhiteSpace(title))
        {
            errors.Add($"Page {number}: a title is required.");
            return null;
        }

        var slug = string.IsNullOrWhiteSpace(section["slug"]) ? title.Trim().ToLowerInvariant().Replace(' ', '-') : section["slug"]!.Trim();
        if (!_slugPattern.IsMatch(slug))
        {
            errors.Add($"Page {number} ('{title}'): the slug '{slug}' may only contain lowercase letters, digits and '-'. Set 'slug' explicitly.");
            return null;
        }

        var columns = new List<ColumnDefinition>();
        var columnSections = section.GetSection("columns").GetChildren().ToList();
        for (var c = 0; c < columnSections.Count; c++)
        {
            var size = ParseSize(columnSections[c]["size"]);
            if (size is null)
            {
                errors.Add($"Page '{title}', column {c + 1}: size must be 'small' or 'full', not '{columnSections[c]["size"]}'.");
                continue;
            }

            var widgets = new List<WidgetDefinition>();
            var widgetSections = columnSections[c].GetSection("widgets").GetChildren().ToList();
            for (var w = 0; w < widgetSections.Count; w++)
            {
                var widget = LoadWidget(widgetSections[w], $"Page '{title}', column {c + 1}, widget {w + 1}", catalog, errors);
                if (widget is not null)
                {
                    widgets.Add(widget);
                }
            }

            columns.Add(new ColumnDefinition(size.Value, widgets));
        }

        return new PageDefinition(title, slug, columns);
    }

    private static ColumnSize? ParseSize(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "small" => ColumnSize.Small,
        "full" => ColumnSize.Full,
        _ => null,
    };

    private static WidgetDefinition? LoadWidget(IConfigurationSection section, string position, WidgetCatalog catalog, List<string> errors)
    {
        var title = section["title"];
        var where = string.IsNullOrWhiteSpace(title) ? position : $"{position} ('{title}')";
        var type = section["type"];

        if (string.IsNullOrWhiteSpace(type))
        {
            errors.Add($"{where}: a type is required.");
            return null;
        }

        if (!catalog.TryGet(type, out var registration))
        {
            errors.Add($"{where}: unknown widget type '{type}'.");
            return null;
        }

        var settingsValues = section.AsEnumerable(makePathsRelative: true)
            .Where(pair => !_hostOwnedKeys.Contains(pair.Key.Split(':')[0], StringComparer.OrdinalIgnoreCase));
        var settingsConfiguration = new ConfigurationBuilder().AddInMemoryCollection(settingsValues).Build();

        object settings;
        try
        {
            settings = settingsConfiguration.Get(registration.SettingsType, o => o.ErrorOnUnknownConfiguration = true)
                ?? Activator.CreateInstance(registration.SettingsType)!; // A widget with no settings block still gets an instance.
        }
        catch (InvalidOperationException ex)
        {
            errors.Add($"{where}: settings for '{type}' could not be read. {ex.Message}");
            return null;
        }

        var problems = SettingsValidator.Validate(settings).Select(p => $"{where}: invalid settings for '{type}': {p}").ToList();

        var refresh = ReadRefresh(section["cache"], registration, where, type, problems);
        errors.AddRange(problems);

        if (problems.Count > 0)
        {
            return null;
        }

        var dataKey = registration.Loader is null ? null : DataKeyOf(type, settings);
        return new WidgetDefinition(type, string.IsNullOrWhiteSpace(title) ? null : title, registration.Component, settings, dataKey, refresh);
    }

    private static TimeSpan? ReadRefresh(string? cache, WidgetRegistration registration, string where, string type, List<string> problems)
    {
        if (registration.Loader is null)
        {
            if (cache is not null)
            {
                problems.Add($"{where}: '{type}' doesn't load data, so it has no 'cache' setting.");
            }

            return null;
        }

        if (cache is null)
        {
            return registration.Loader.DefaultRefresh;
        }

        if (CacheDuration.TryParse(cache, out var duration))
        {
            return duration;
        }

        problems.Add($"{where}: invalid cache duration '{cache}'. Use a whole number and a unit, such as 30s, 15m, 2h or 1d.");
        return null;
    }

    /// <summary>Widgets of the same type with the same settings get the same key, so they share one cache entry.</summary>
    private static string DataKeyOf(string type, object settings) =>
        $"{type.ToLowerInvariant()}|{JsonSerializer.Serialize(settings, settings.GetType())}";
}
