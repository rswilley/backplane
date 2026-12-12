namespace Backplane.Abstractions;

/// <summary>A link a module adds to the host's navigation.</summary>
/// <param name="Title">The text shown in the navigation.</param>
/// <param name="Href">The link target, such as <c>/tasks</c>.</param>
public sealed record NavItem(string Title, string Href);
