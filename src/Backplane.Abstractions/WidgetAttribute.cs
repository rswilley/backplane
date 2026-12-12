namespace Backplane.Abstractions;

/// <summary>Marks a component as a widget that dashboard pages can use by its type name.</summary>
/// <param name="type">
/// The widget type used in the dashboard file: <c>&lt;moduleid&gt;.&lt;name&gt;</c>,
/// or just <c>&lt;moduleid&gt;</c> for a module's only widget.
/// </param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class WidgetAttribute(string type) : Attribute
{
    public string Type { get; } = type;
}
