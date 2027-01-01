using Lucarne.Core.Sessions;

namespace Lucarne.Core.Tests.Sessions;

/// <summary>
/// When a server that restarted may be called back. Saying it too early is the failure that matters:
/// the port keeps answering while the server stops, and an update can restart it twice.
/// </summary>
public sealed class RestartWatchTests
{
    private const ProbeOutcome A = ProbeOutcome.Answered;
    private const ProbeOutcome S = ProbeOutcome.Silent;
    private const ProbeOutcome V = ProbeOutcome.VpnDown;

    private static readonly DateTime T0 = new(2027, 1, 1, 18, 0, 0, DateTimeKind.Utc);

    private readonly RestartWatch _watch = new(T0);
    private int _second;

    [Fact]
    public void A_server_still_answering_while_it_stops_is_not_back()
    {
        // 95 is the first answer after the silence; 155 is 60 s later.
        Assert.Equal([(155, RestartNotice.Back)], Play((20, A), (90, S), (155, A)));
        Assert.Equal(T0.AddSeconds(95), _watch.BackAtUtc);
        Assert.Equal(RestartPhase.Back, _watch.Phase);
    }

    [Fact]
    public void A_second_restart_starts_the_confirmation_again() =>
        Assert.Equal([(145, RestartNotice.Back)], Play((20, S), (50, A), (80, S), (145, A)));

    [Fact]
    public void A_port_that_never_went_silent_counts_as_back_after_ten_minutes()
    {
        Assert.Empty(Play((595, A)));
        Assert.Equal([(600, RestartNotice.Back)], Play((600, A)));
        Assert.Equal(T0.AddSeconds(600), _watch.BackAtUtc);
    }

    [Fact]
    public void Thirty_minutes_without_an_answer_is_said_once_and_the_watch_goes_on()
    {
        Assert.Equal(TimeSpan.FromSeconds(5), _watch.Interval);
        Assert.Equal([(1800, RestartNotice.Overdue)], Play((1860, S)));
        Assert.Equal(RestartPhase.Overdue, _watch.Phase);
        Assert.Equal(TimeSpan.FromSeconds(30), _watch.Interval);
        Assert.Equal([(1950, RestartNotice.Back)], Play((1950, A)));
    }

    [Fact]
    public void Time_without_the_tunnel_is_not_counted()
    {
        Assert.Empty(Play((600, S), (4200, V)));
        Assert.Equal(RestartPhase.VpnDown, _watch.Phase);

        // 600 s before the tunnel went, 1200 s from the first probe after it came back at 4205.
        Assert.Equal([(5405, RestartNotice.Overdue)], Play((5405, S)));
    }

    [Fact]
    public void Losing_the_tunnel_starts_the_confirmation_again() =>
        Assert.Equal([(365, RestartNotice.Back)], Play((20, S), (50, A), (300, V), (365, A)));

    [Fact]
    public void A_computer_waking_up_does_not_confirm_with_an_answer_from_before()
    {
        Assert.Empty(Play((20, S), (50, A)));

        Assert.Equal(RestartNotice.None, _watch.Observe(T0.AddHours(8), A));
        Assert.Equal(RestartNotice.Back, _watch.Observe(T0.AddHours(8).AddSeconds(60), A));
    }

    [Fact]
    public void A_computer_waking_up_does_not_raise_the_alarm()
    {
        Assert.Empty(Play((20, S)));

        Assert.Equal(RestartNotice.None, _watch.Observe(T0.AddHours(8), S));
        Assert.Equal(RestartPhase.Waiting, _watch.Phase);
    }

    [Fact]
    public void The_watch_ends_after_a_day()
    {
        Assert.Equal(RestartNotice.None, _watch.Observe(T0.AddHours(24), S));
        Assert.Equal(RestartPhase.Expired, _watch.Phase);
    }

    [Fact]
    public void Nothing_more_is_said_once_the_server_is_back()
    {
        Assert.Single(Play((20, S), (85, A)));
        Assert.Empty(Play((4000, S), (5000, A)));
        Assert.Equal(RestartPhase.Back, _watch.Phase);
    }

    /// <summary>Observes at the watch's own pace up to each second, and returns what it said.</summary>
    private List<(int At, RestartNotice Notice)> Play(params (int Until, ProbeOutcome Outcome)[] segments)
    {
        List<(int, RestartNotice)> said = [];
        foreach (var (until, outcome) in segments)
        {
            while (_second < until)
            {
                _second += (int)_watch.Interval.TotalSeconds;
                if (_watch.Observe(T0.AddSeconds(_second), outcome) is var notice and not RestartNotice.None)
                {
                    said.Add((_second, notice));
                }
            }
        }

        return said;
    }
}
