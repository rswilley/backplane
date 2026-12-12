namespace Backplane.Abstractions;

/// <summary>The data a widget's loader produces. The host shows an empty state when <see cref="IsEmpty"/> is true.</summary>
public interface IWidgetData
{
    /// <summary>True when there is nothing to show, such as a feed with no items.</summary>
    bool IsEmpty { get; }
}
