namespace Lucarne.Core.Sessions;

/// <summary>
/// Probes a server that restarted and feeds <see cref="RestartWatch"/>, one step at a time. The
/// caller owns the timer, and calls from one thread.
/// </summary>
/// <param name="utcNow">The clock.</param>
/// <param name="vpn">The state of the profile the connection names, asked at every step. Nothing is
/// probed without it, and nothing here ever raises it.</param>
/// <param name="probe">One probe of the server.</param>
public sealed class RestartMonitor(Func<DateTime> utcNow, Func<VpnState> vpn, Func<CancellationToken, Task<bool>> probe) : IDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private bool _stepping;
    private bool _disposed;

    public RestartWatch Watch { get; } = new(utcNow());

    /// <summary>
    /// Probes once and returns what to tell the user. Says nothing while another step is running, nor
    /// once disposed: a probe lasts seconds, and by the time it answers the user may have reconnected
    /// or closed the tab.
    /// </summary>
    public async Task<RestartNotice> StepAsync()
    {
        if (_disposed || _stepping)
        {
            return RestartNotice.None;
        }

        _stepping = true;
        try
        {
            var outcome = ProbeOutcome.VpnDown;
            if (vpn() != VpnState.NotConnected)
            {
                // Back on the caller's thread: everything below belongs to it.
                outcome = await probe(_stop.Token).ConfigureAwait(true) ? ProbeOutcome.Answered : ProbeOutcome.Silent;
            }

            return _disposed ? RestartNotice.None : Watch.Observe(utcNow(), outcome);
        }
        finally
        {
            _stepping = false;
        }
    }

    /// <summary>Ends the watch, and the probe in flight with it.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _stop.Cancel();
        _stop.Dispose();
    }
}
