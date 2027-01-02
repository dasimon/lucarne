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
/// An answer is not a return. The port can go on answering for long while the server installs its
/// updates and stops, so a silence has to be seen first, and one missed answer is not a silence; an
/// update can restart a server twice, so the answers then have to hold for a minute.
/// </para>
/// <para>
/// Only time the server was actually being probed counts towards "late": neither the time without
/// the tunnel, nor the hours the computer running Lucarne spent asleep.
/// </para>
/// </remarks>
public sealed class RestartWatch(DateTime startedUtc)
{
    /// <summary>How long the answers must hold.</summary>
    private static readonly TimeSpan Confirmation = TimeSpan.FromSeconds(60);

    /// <summary>Since the restart, for a port that was never seen silent: it was quicker than two
    /// probes, or it happened while this computer slept.</summary>
    private static readonly TimeSpan NeverSilent = TimeSpan.FromMinutes(30);

    /// <summary>After waking up, or once the tunnel is back: time for the network to settle, during
    /// which a silence says nothing about the server.</summary>
    private static readonly TimeSpan Settling = TimeSpan.FromSeconds(60);

    private const int SilencesToBelieve = 2;

    private static readonly TimeSpan Late = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan GiveUp = TimeSpan.FromHours(24);

    /// <summary>Longer than any interval plus its probe: beyond it, the computer was asleep.</summary>
    private static readonly TimeSpan LongestGap = TimeSpan.FromMinutes(2);

    private DateTime _lastUtc = startedUtc;
    private TimeSpan _probed;
    private DateTime? _answeringSince;
    private DateTime _settledUtc = startedUtc;
    private int _silences;
    private bool _saidLate;

    public DateTime StartedUtc { get; } = startedUtc;

    public RestartPhase Phase { get; private set; }

    /// <summary>True once the server has been seen to stop.</summary>
    public bool WentSilent { get; private set; }

    /// <summary>The first of the answers that held, which is when the server came back: the
    /// confirmation is Lucarne's delay, not the server's.</summary>
    public DateTime? BackAtUtc { get; private set; }

    /// <summary>Time to leave before the next probe. Short until the server has been seen to stop: a
    /// virtual machine can be back after some ten seconds of silence, which has to hold two
    /// probes.</summary>
    public TimeSpan Interval =>
        _probed >= Late ? TimeSpan.FromSeconds(30)
        : WentSilent ? TimeSpan.FromSeconds(5)
        : TimeSpan.FromSeconds(1);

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
            _silences = 0;
            _settledUtc = nowUtc + Settling;
        }

        if (outcome == ProbeOutcome.VpnDown)
        {
            _answeringSince = null;
            _silences = 0;
            Phase = RestartPhase.VpnDown;
            return RestartNotice.None;
        }

        if (Phase == RestartPhase.VpnDown)
        {
            _settledUtc = nowUtc + Settling;
        }
        else
        {
            _probed += gap;
        }

        Phase = _saidLate ? RestartPhase.Overdue : RestartPhase.Waiting;
        return outcome == ProbeOutcome.Answered ? ObserveAnswer(nowUtc) : ObserveSilence(nowUtc);
    }

    private RestartNotice ObserveAnswer(DateTime nowUtc)
    {
        _silences = 0;
        _answeringSince ??= nowUtc;
        if (nowUtc - _answeringSince < Confirmation || (!WentSilent && nowUtc - StartedUtc < NeverSilent))
        {
            return RestartNotice.None;
        }

        BackAtUtc = WentSilent ? _answeringSince : nowUtc;
        Phase = RestartPhase.Back;
        return RestartNotice.Back;
    }

    private RestartNotice ObserveSilence(DateTime nowUtc)
    {
        _answeringSince = null;
        if (nowUtc >= _settledUtc && ++_silences >= SilencesToBelieve)
        {
            WentSilent = true;
        }

        if (_saidLate || _probed < Late)
        {
            return RestartNotice.None;
        }

        _saidLate = true;
        Phase = RestartPhase.Overdue;
        return RestartNotice.Overdue;
    }
}
