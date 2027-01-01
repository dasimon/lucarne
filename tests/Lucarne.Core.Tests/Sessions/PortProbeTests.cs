using System.Net;
using System.Net.Sockets;
using Lucarne.Core.Sessions;

namespace Lucarne.Core.Tests.Sessions;

/// <summary>
/// The probe of a server that is restarting. It runs on a timer, for hours, against a machine that
/// is expected not to answer: every way of not answering has to come back as <c>false</c>.
/// </summary>
public sealed class PortProbeTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(3);

    [Fact]
    public async Task A_listening_port_answers()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        Assert.True(await PortProbe.AnswersAsync("127.0.0.1", PortOf(listener), Limit, CancellationToken.None));
    }

    [Fact]
    public async Task A_closed_port_does_not()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = PortOf(listener);
        listener.Stop();

        Assert.False(await PortProbe.AnswersAsync("127.0.0.1", port, Limit, CancellationToken.None));
    }

    [Theory]
    [InlineData("nowhere.invalid")]
    [InlineData("")]
    [InlineData("not a host")]
    public async Task An_unusable_host_does_not_answer_and_does_not_throw(string host) =>
        Assert.False(await PortProbe.AnswersAsync(host, 3389, Limit, CancellationToken.None));

    [Fact]
    public async Task An_unusable_port_does_not_answer_and_does_not_throw() =>
        Assert.False(await PortProbe.AnswersAsync("127.0.0.1", 70000, Limit, CancellationToken.None));

    [Fact]
    public async Task A_cancelled_probe_does_not_answer()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        Assert.False(await PortProbe.AnswersAsync("127.0.0.1", PortOf(listener), Limit, new CancellationToken(canceled: true)));
    }

    private static int PortOf(TcpListener listener) => ((IPEndPoint)listener.LocalEndpoint).Port;
}
