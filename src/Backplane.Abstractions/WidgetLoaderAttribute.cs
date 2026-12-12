namespace Backplane.Abstractions;

/// <summary>Declares the loader of a widget that shows loaded data, and how often the host refreshes it.</summary>
/// <param name="loaderType">A type implementing <see cref="IWidgetLoader{TSettings, TData}"/> that the module registers.</param>
/// <param name="defaultRefreshMinutes">The refresh interval used unless the dashboard file sets <c>cache</c>.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class WidgetLoaderAttribute(Type loaderType, int defaultRefreshMinutes) : Attribute
{
    public Type LoaderType { get; } = loaderType;

    public int DefaultRefreshMinutes { get; } = defaultRefreshMinutes;
}
