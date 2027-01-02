using Lucarne.Core.Sessions;

namespace Lucarne.Core.Tests.Sessions;

/// <summary>
/// The probes around <see cref="RestartWatch"/>. A probe lasts up to three seconds, which is long
/// enough for the user to reconnect by hand or to close the tab: what it brings back then is stale.
/// </summary>
public sealed class RestartMonitorTests : IDisposable
{
    private readonly RestartMonitor _monitor;
    private DateTime _now = new(2027, 1, 1, 18, 0, 0, DateTimeKind.Utc);
    private VpnState _vpn = VpnState.NotRequired;
    private TaskCompletionSource<bool> _answer = new();
    private int _probes;

    public RestartMonitorTests()
    {
        _monitor = new RestartMonitor(() => _now, () => _vpn, _ =>
        {
            _probes++;
            return _answer.Task;
        });
    }

    [Fact]
    public async Task With_the_tunnel_down_nothing_is_probed()
    {
        _vpn = VpnState.NotConnected;

        Assert.Equal(RestartNotice.None, await BoundedStepAsync());

        Assert.Equal(0, _probes);
        Assert.Equal(RestartPhase.VpnDown, _monitor.Watch.Phase);
    }

    [Fact]
    public async Task A_server_that_stops_then_answers_for_a_minute_is_back()
    {
        await StepAsync(5, answers: false);
        await StepAsync(5, answers: false);
        await StepAsync(5, answers: true);

        Assert.Equal(RestartNotice.Back, await StepAsync(60, answers: true));
    }

    [Fact]
    public async Task A_step_during_a_probe_does_not_start_a_second_one()
    {
        var first = _monitor.StepAsync();

        Assert.Equal(RestartNotice.None, await BoundedStepAsync());
        Assert.Equal(1, _probes);

        _answer.SetResult(false);
        await first;
    }

    [Fact]
    public async Task Nothing_is_said_once_disposed()
    {
        await StepAsync(5, answers: false);
        await StepAsync(5, answers: false);
        await StepAsync(5, answers: true);

        _now = _now.AddSeconds(60);
        _answer = new TaskCompletionSource<bool>();
        var pending = _monitor.StepAsync();
        _monitor.Dispose();
        _answer.SetResult(true);

        Assert.Equal(RestartNotice.None, await pending);
        Assert.NotEqual(RestartPhase.Back, _monitor.Watch.Phase);

        int probes = _probes;
        Assert.Equal(RestartNotice.None, await BoundedStepAsync());
        Assert.Equal(probes, _probes);
    }

    public void Dispose() => _monitor.Dispose();

    /// <summary>For a step that must not probe: one that did would wait for an answer that never
    /// comes, and hang the run instead of failing.</summary>
    private Task<RestartNotice> BoundedStepAsync() =>
        _monitor.StepAsync().WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

    private Task<RestartNotice> StepAsync(int seconds, bool answers)
    {
        _now = _now.AddSeconds(seconds);
        _answer = new TaskCompletionSource<bool>();
        _answer.SetResult(answers);
        return _monitor.StepAsync();
    }
}
