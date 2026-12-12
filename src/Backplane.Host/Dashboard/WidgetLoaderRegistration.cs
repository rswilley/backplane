using Backplane.Abstractions;

namespace Backplane.Host.Dashboard;

/// <summary>A widget's loader, with the call to it already bound to the widget's settings and data types.</summary>
internal sealed record WidgetLoaderRegistration(
    Type LoaderType,
    TimeSpan DefaultRefresh,
    Func<IServiceProvider, object, CancellationToken, Task<IWidgetData>> LoadAsync);
