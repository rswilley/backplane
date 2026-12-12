using Backplane.Abstractions;
using Backplane.Host.Dashboard;
using Backplane.Host.Tests.Support;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Backplane.Host.Tests;

public sealed class LoadingWidgetPageTests
{
    private const string Dashboard = """
        pages:
          - title: Home
            columns:
              - size: full
                widgets:
                  - type: test.data
                    title: Feed
                    name: a
        """;

    [Fact]
    public async Task Page_WithLoadingWidget_ShowsLoadingStateThenTheData()
    {
        var gate = new TaskCompletionSource<TestData>();
        var loader = new ControllableLoader { Handler = (_, _) => gate.Task };
        await using var factory = CreateFactory(loader);
        using var client = factory.CreateClient();
        var loaded = WaitForChange(factory);

        var before = await client.GetStringAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);
        gate.SetResult(new TestData("fresh data"));
        await loaded;
        var after = await client.GetStringAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Contains("Loading", before, StringComparison.Ordinal);
        Assert.DoesNotContain("fresh data", before, StringComparison.Ordinal);
        Assert.Contains("fresh data", after, StringComparison.Ordinal);
        Assert.DoesNotContain("Loading…", after, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Page_WithEmptyData_ShowsEmptyState()
    {
        var loader = new ControllableLoader { Handler = (_, _) => Task.FromResult(new TestData("x", Empty: true)) };

        var html = await LoadedPageAsync(loader);

        Assert.Contains("Nothing to show.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Page_WhenFirstLoadFails_ShowsErrorInTheTile()
    {
        var loader = new ControllableLoader { Handler = (_, _) => throw new InvalidOperationException("nope") };

        var html = await LoadedPageAsync(loader);

        Assert.Contains("couldn't load its data", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Render_NeverCallsTheLoader()
    {
        var gate = new TaskCompletionSource<TestData>();
        var started = new TaskCompletionSource();
        var loader = new ControllableLoader { Handler = (_, _) => { started.TrySetResult(); return gate.Task; } };
        await using var factory = CreateFactory(loader);
        using var client = factory.CreateClient();
        await started.Task;

        await client.GetStringAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);
        await client.GetStringAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(1, loader.Calls);
        gate.SetResult(new TestData("done"));
    }

    private static async Task<string> LoadedPageAsync(ControllableLoader loader)
    {
        var gate = new TaskCompletionSource();
        var inner = loader.Handler;
        loader.Handler = async (settings, ct) =>
        {
            await gate.Task;
            return await inner(settings, ct);
        };
        await using var factory = CreateFactory(loader);
        using var client = factory.CreateClient();
        var loaded = WaitForChange(factory);
        gate.SetResult();
        await loaded;
        return await client.GetStringAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);
    }

    private static Task WaitForChange(WebApplicationFactory<Program> factory)
    {
        var source = new TaskCompletionSource();
        factory.Services.GetRequiredService<WidgetRefreshService>().Changed += _ => source.TrySetResult();
        return source.Task;
    }

    private static WebApplicationFactory<Program> CreateFactory(ControllableLoader loader) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Backplane:DashboardFile", DashboardFiles.Write(Dashboard));
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IDashboardModule, TestModule>();
                services.AddSingleton(loader);
            });
        });
}
