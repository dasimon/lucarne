using System.Net.Sockets;

namespace Lucarne.Core.Sessions;

/// <summary>
/// Whether a server accepts connections on a port. The connection is closed as soon as it is
/// accepted: nothing is sent, so there is no logon to refuse and no session to leave open.
/// </summary>
public static class PortProbe
{
    /// <summary>
    /// True when <paramref name="host"/> accepted a connection within <paramref name="timeout"/>.
    /// Never throws: a refusal, an unknown name, a delay or a cancellation is a server that does not
    /// answer, which is what a restarting one is expected to do.
    /// </summary>
    public static async Task<bool> AnswersAsync(string host, int port, TimeSpan timeout, CancellationToken cancellation)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(timeout);
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(host, port, limit.Token).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException or ArgumentException)
        {
            return false;
        }
    }
}
