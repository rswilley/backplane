using Backplane.Abstractions;
using Microsoft.AspNetCore.Components.Rendering;

namespace Backplane.Host.Tests.Support;

public sealed record DataSettings
{
    public string? Name { get; init; }
}

public sealed record TestData(string Text, bool Empty = false) : IWidgetData
{
    public bool IsEmpty => Empty;
}

/// <summary>A loader whose behaviour each test sets, so tests control when and how a load finishes.</summary>
public sealed class ControllableLoader : IWidgetLoader<DataSettings, TestData>
{
    public Func<DataSettings, CancellationToken, Task<TestData>> Handler { get; set; } = (_, _) => Task.FromResult(new TestData("default"));

    public int Calls { get; private set; }

    public Task<TestData> LoadAsync(DataSettings settings, CancellationToken cancellationToken)
    {
        Calls++;
        return Handler(settings, cancellationToken);
    }
}

[Widget("test.data")]
[WidgetLoader(typeof(ControllableLoader), defaultRefreshMinutes: 5)]
public sealed class DataWidget : DashboardWidget<DataSettings, TestData>
{
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "p");
        builder.AddAttribute(1, "class", "data");
        builder.AddContent(2, Data.Text);
        builder.CloseElement();
    }
}
