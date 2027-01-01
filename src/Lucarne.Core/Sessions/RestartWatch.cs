namespace Lucarne.Core.Sessions;

/// <summary>What one probe of the server found.</summary>
public enum ProbeOutcome
{
    /// <summary>No answer: refused, unreachable or too slow.</summary>
    Silent = 0,

    /// <summary>The Remote Desktop port accepted a connection.</summary>
    Answered = 1,

    /// <summary>Not probed: the VPN profile the connection names is not up.</summary>
    VpnDown = 2,
}

/// <summary>Where the wait for a restarted server stands.</summary>
public enum RestartPhase
{
    Waiting = 0,

    /// <summary>Suspended until the tunnel is back.</summary>
    VpnDown = 1,

    /// <summary>Said to be late; still being watched.</summary>
    Overdue = 2,

    Back = 3,

    /// <summary>Given up, a day after the restart.</summary>
    Expired = 4,
}

/// <summary>What the user must be told, if anything.</summary>
public enum RestartNotice
{
    None = 0,
    Back = 1,
    Overdue = 2,
}

/// <summary>
/// Decides when a server that restarted is back, or late, from the probes made of its Remote
/// Desktop port. It opens nothing and waits for nothing: the caller probes every
/// <see cref="Interval"/> and hands over what it found.
/// </summary>
/// <remarks>
/// <para>
/// An answer is not a return. The port goes on answering while the server stops, so a silence has to
/// be seen first; and an update can restart a server twice, so the answers then have to hold for a
/// minute.
/// </para>
/// <para>
/// Only time the server was actually being probed counts towards "late": neither the time without
/// the tunnel, nor the hours the computer running Lucarne spent asleep.
/// </para>
/// </remarks>
public sealed class RestartWatch(DateTime startedUtc)
{
    /// <summary>How long the answers must hold, once the server has been seen silent.</summary>
    private static readonly TimeSpan Confirmation = TimeSpan.FromSeconds(60);

    /// <summary>A port that never went silent: the restart was quicker than two probes, or the
    /// server never stopped. Either way it can be worked on.</summary>
    private static readonly TimeSpan NeverSilent = TimeSpan.FromMinutes(10);

    private static readonly TimeSpan Late = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan GiveUp = TimeSpan.FromHours(24);

    /// <summary>Longer than any interval plus its probe: beyond it, the computer was asleep.</summary>
    private static readonly TimeSpan LongestGap = TimeSpan.FromMinutes(2);

    private DateTime _lastUtc = startedUtc;
    private TimeSpan _probed;
    private DateTime? _answeringSince;
    private bool _wentSilent;
    private bool _saidLate;

    public DateTime StartedUtc { get; } = startedUtc;

    public RestartPhase Phase { get; private set; }

    /// <summary>The first of the answers that held, which is when the server came back: the
    /// confirmation is Lucarne's delay, not the server's.</summary>
    public DateTime? BackAtUtc { get; private set; }

    /// <summary>Time to leave before the next probe.</summary>
    public TimeSpan Interval => _probed < Late ? TimeSpan.FromSeconds(5) : TimeSpan.FromSeconds(30);

    /// <summary>Takes one probe into account and returns what to tell the user about it.</summary>
    public RestartNotice Observe(DateTime nowUtc, ProbeOutcome outcome)
    {
        if (Phase is RestartPhase.Back or RestartPhase.Expired)
        {
            return RestartNotice.None;
        }

        if (nowUtc - StartedUtc >= GiveUp)
        {
            Phase = RestartPhase.Expired;
            return RestartNotice.None;
        }

        var gap = nowUtc - _lastUtc;
        _lastUtc = nowUtc;
        if (gap < TimeSpan.Zero || gap > LongestGap)
        {
            gap = TimeSpan.Zero;
            _answeringSince = null;
        }

        if (outcome == ProbeOutcome.VpnDown)
        {
            _answeringSince = null;
            Phase = RestartPhase.VpnDown;
            return RestartNotice.None;
        }

        if (Phase != RestartPhase.VpnDown)
        {
            _probed += gap;
        }

        Phase = _saidLate ? RestartPhase.Overdue : RestartPhase.Waiting;
        return outcome == ProbeOutcome.Answered ? ObserveAnswer(nowUtc) : ObserveSilence();
    }

    private RestartNotice ObserveAnswer(DateTime nowUtc)
    {
        _answeringSince ??= nowUtc;
        if (_wentSilent ? nowUtc - _answeringSince < Confirmation : _probed < NeverSilent)
        {
            return RestartNotice.None;
        }

        BackAtUtc = _wentSilent ? _answeringSince : nowUtc;
        Phase = RestartPhase.Back;
        return RestartNotice.Back;
    }

    private RestartNotice ObserveSilence()
    {
        _wentSilent = true;
        _answeringSince = null;
        if (_saidLate || _probed < Late)
        {
            return RestartNotice.None;
        }

        _saidLate = true;
        Phase = RestartPhase.Overdue;
        return RestartNotice.Overdue;
    }
}
