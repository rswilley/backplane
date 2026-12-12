using System.Net;
using Backplane.Modules.Rss.Features.Feed;

namespace Backplane.Modules.Rss.Tests.Features.Feed;

public sealed class PublicAddressGuardTests
{
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("10.1.2.3")]
    [InlineData("172.16.0.1")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.1.10")]
    [InlineData("169.254.169.254")]
    [InlineData("100.64.0.1")]
    [InlineData("0.0.0.0")]
    [InlineData("fe80::1")]
    [InlineData("fd00::1")]
    [InlineData("::ffff:10.0.0.1")]
    [InlineData("::ffff:127.0.0.1")]
    public void IsPrivate_WithInternalAddress_ReturnsTrue(string address) =>
        Assert.True(PublicAddressGuard.IsPrivate(IPAddress.Parse(address)));

    [Theory]
    [InlineData("93.184.216.34")]
    [InlineData("8.8.8.8")]
    [InlineData("172.32.0.1")]
    [InlineData("172.15.0.1")]
    [InlineData("2606:4700:4700::1111")]
    public void IsPrivate_WithPublicAddress_ReturnsFalse(string address) =>
        Assert.False(PublicAddressGuard.IsPrivate(IPAddress.Parse(address)));

    [Fact]
    public async Task Handler_WhenPrivateAddressesAreNotAllowed_RefusesLoopback()
    {
        using var client = new HttpClient(PublicAddressGuard.CreateHandler(allowPrivateAddresses: false));

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(new Uri("http://127.0.0.1:9/feed.xml"), TestContext.Current.CancellationToken));

        Assert.Contains("AllowPrivateAddresses", ex.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handler_WhenPrivateAddressesAreAllowed_DoesNotRefuseLoopback()
    {
        using var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var client = new HttpClient(PublicAddressGuard.CreateHandler(allowPrivateAddresses: true));
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var accepting = Task.Run(async () =>
        {
            using var socket = await listener.AcceptSocketAsync(TestContext.Current.CancellationToken);
            await socket.SendAsync("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\nok"u8.ToArray(), TestContext.Current.CancellationToken);
        }, TestContext.Current.CancellationToken);

        var body = await client.GetStringAsync(new Uri($"http://127.0.0.1:{port}/feed.xml"), TestContext.Current.CancellationToken);
        await accepting;

        Assert.Equal("ok", body);
    }
}
