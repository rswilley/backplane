using Backplane.Host.Dashboard;
using Backplane.Host.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Backplane.Host.Tests;

public sealed class WidgetRefreshServiceTests
{
    private static readonly WidgetCatalog _catalog = WidgetCatalog.Create([new TestModule()]);

    [Fact]
    public async Task Start_LoadsEachWidgetInTheBackground_AndCachesTheResult()
    {
        await using var fixture = Fixture.Create("- type: test.data\n  name: a");
        fixture.Loader.Handler = (s, _) => Task.FromResult(new TestData($"hello {s.Name}"));

        await fixture.StartAndWaitForChangeAsync();

        var snapshot = fixture.Service.GetSnapshot(fixture.Key);
        Assert.Equal(WidgetDataState.Ready, snapshot.State);
        Assert.Equal(new TestData("hello a"), snapshot.Data);
    }

    [Fact]
    public async Task GetSnapshot_BeforeTheFirstLoadFinishes_IsLoading()
    {
        await using var fixture = Fixture.Create("- type: test.data\n  name: a");
        var gate = new TaskCompletionSource<TestData>();
        fixture.Loader.Handler = (_, _) => gate.Task;

        await fixture.Service.StartAsync(TestContext.Current.CancellationToken);

        Assert.Equal(WidgetDataState.Loading, fixture.Service.GetSnapshot(fixture.Key).State);
        gate.SetResult(new TestData("done"));
    }

    [Fact]
    public async Task Refresh_AfterTheInterval_LoadsAgain_ButNotBefore()
    {
        await using var fixture = Fixture.Create("- type: test.data\n  name: a\n  cache: 10m");
        var count = 0;
        fixture.Loader.Handler = (_, _) => Task.FromResult(new TestData($"load {++count}"));
        await fixture.StartAndWaitForChangeAsync();

        fixture.Time.Advance(TimeSpan.FromMinutes(9));
        Assert.Equal(1, fixture.Loader.Calls);

        var changed = fixture.NextChange();
        fixture.Time.Advance(TimeSpan.FromMinutes(1));
        await changed;

        Assert.Equal(new TestData("load 2"), fixture.Service.GetSnapshot(fixture.Key).Data);
    }

    [Fact]
    public async Task Start_WithIdenticalWidgets_LoadsOnceAndSharesTheEntry()
    {
        await using var fixture = Fixture.Create("- type: test.data\n  name: a\n  title: One\n- type: test.data\n  name: a\n  title: Two");

        await fixture.StartAndWaitForChangeAsync();

        Assert.Equal(1, fixture.Loader.Calls);
    }

    [Fact]
    public async Task Refresh_WhenFirstLoadFails_IsFailed()
    {
        await using var fixture = Fixture.Create("- type: test.data\n  name: a");
        fixture.Loader.Handler = (_, _) => throw new InvalidOperationException("nope");

        await fixture.StartAndWaitForChangeAsync();

        var snapshot = fixture.Service.GetSnapshot(fixture.Key);
        Assert.Equal(WidgetDataState.Failed, snapshot.State);
        Assert.Null(snapshot.Data);
    }

    [Fact]
    public async Task Refresh_WhenALaterLoadFails_KeepsLastGoodDataAndFlagsIt()
    {
        await using var fixture = Fixture.Create("- type: test.data\n  name: a\n  cache: 10m");
        await fixture.StartAndWaitForChangeAsync();
        fixture.Loader.Handler = (_, _) => throw new InvalidOperationException("nope");

        var changed = fixture.NextChange();
        fixture.Time.Advance(TimeSpan.FromMinutes(10));
        await changed;

        var snapshot = fixture.Service.GetSnapshot(fixture.Key);
        Assert.Equal(WidgetDataState.Ready, snapshot.State);
        Assert.Equal(new TestData("default"), snapshot.Data);
        Assert.True(snapshot.RefreshFailed);
    }

    [Fact]
    public async Task Refresh_AfterAFailedRefreshSucceeds_ClearsTheFlag()
    {
        await using var fixture = Fixture.Create("- type: test.data\n  name: a\n  cache: 10m");
        await fixture.StartAndWaitForChangeAsync();
        fixture.Loader.Handler = (_, _) => throw new InvalidOperationException("nope");
        var failed = fixture.NextChange();
        fixture.Time.Advance(TimeSpan.FromMinutes(10));
        await failed;
        fixture.Loader.Handler = (_, _) => Task.FromResult(new TestData("recovered"));

        var recovered = fixture.NextChange();
        fixture.Time.Advance(TimeSpan.FromMinutes(10));
        await recovered;

        var snapshot = fixture.Service.GetSnapshot(fixture.Key);
        Assert.False(snapshot.RefreshFailed);
        Assert.Equal(new TestData("recovered"), snapshot.Data);
    }

    [Fact]
    public async Task Refresh_WhenALoaderHangs_CancelsItAfterTheTimeoutAndTreatsItAsAFailure()
    {
        await using var fixture = Fixture.Create("- type: test.data\n  name: a");
        var started = new TaskCompletionSource();
        var token = CancellationToken.None;
        fixture.Loader.Handler = async (_, ct) =>
        {
            token = ct;
            started.SetResult();
            await Task.Delay(Timeout.Infinite, ct);
            return new TestData("never");
        };
        var changed = fixture.NextChange();
        await fixture.Service.StartAsync(TestContext.Current.CancellationToken);
        await started.Task;

        fixture.Time.Advance(WidgetRefreshService.LoadTimeout);
        await changed;

        Assert.True(token.IsCancellationRequested);
        Assert.Equal(WidgetDataState.Failed, fixture.Service.GetSnapshot(fixture.Key).State);
    }

    [Fact]
    public async Task Refresh_WhenOneWidgetFails_OtherWidgetsStillLoad()
    {
        await using var fixture = Fixture.Create("- type: test.data\n  name: bad\n- type: test.data\n  name: good");
        fixture.Loader.Handler = (s, _) => s.Name == "bad" ? throw new InvalidOperationException("nope") : Task.FromResult(new TestData("fine"));
        var changes = new List<string>();
        var both = new TaskCompletionSource();
        fixture.Service.Changed += key =>
        {
            lock (changes)
            {
                changes.Add(key);
                if (changes.Count == 2)
                {
                    both.SetResult();
                }
            }
        };

        await fixture.Service.StartAsync(TestContext.Current.CancellationToken);
        await both.Task;

        Assert.Equal(WidgetDataState.Failed, fixture.Service.GetSnapshot(fixture.Keys[0]).State);
        Assert.Equal(WidgetDataState.Ready, fixture.Service.GetSnapshot(fixture.Keys[1]).State);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private Fixture(WidgetRefreshService service, FakeTimeProvider time, ControllableLoader loader, IReadOnlyList<string> keys)
        {
            Service = service;
            Time = time;
            Loader = loader;
            Keys = keys;
        }

        public WidgetRefreshService Service { get; }

        public FakeTimeProvider Time { get; }

        public ControllableLoader Loader { get; }

        public IReadOnlyList<string> Keys { get; }

        public string Key => Keys[0];

        public static Fixture Create(string widgetsYaml)
        {
            var indented = string.Join("\n", widgetsYaml.Split('\n').Select(l => "          " + l));
            var yaml = $"pages:\n  - title: P\n    columns:\n      - size: full\n        widgets:\n{indented}\n";
            var dashboard = DashboardLoader.Load(DashboardFiles.Write(yaml), _catalog);
            var loader = new ControllableLoader();
            var services = new ServiceCollection().AddSingleton(loader).BuildServiceProvider();
            var time = new FakeTimeProvider();
            var service = new WidgetRefreshService(dashboard, _catalog, services.GetRequiredService<IServiceScopeFactory>(), time, NullLogger<WidgetRefreshService>.Instance);
            var keys = dashboard.Pages[0].Columns[0].Widgets.Select(w => w.DataKey!).Distinct(StringComparer.Ordinal).ToList();
            return new Fixture(service, time, loader, keys);
        }

        public Task NextChange()
        {
            var source = new TaskCompletionSource();
            Service.Changed += _ => source.TrySetResult();
            return source.Task;
        }

        public async Task StartAndWaitForChangeAsync()
        {
            var changed = NextChange();
            await Service.StartAsync(TestContext.Current.CancellationToken);
            await changed;
        }

        public async ValueTask DisposeAsync() => await Service.StopAsync(CancellationToken.None);
    }
}
