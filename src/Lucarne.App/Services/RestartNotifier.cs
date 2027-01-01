using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Lucarne.App.Services;

/// <summary>
/// Windows notifications about servers that restarted, each one leading back to its session.
/// </summary>
/// <remarks>
/// <para>
/// Windows Forms' <see cref="System.Windows.Forms.NotifyIcon"/> rather than a WinRT toast: a toast
/// from an unpackaged application needs an identity registered on the machine, and Lucarne is one
/// executable that installs nothing.
/// </para>
/// <para>
/// One icon per notification, because <c>BalloonTipClicked</c> does not say which balloon was
/// clicked. The icon stays until it is clicked or <see cref="Clear"/>ed: it is what receives the
/// click, so a balloon whose icon is gone leads nowhere.
/// </para>
/// Used on the UI thread only.
/// </remarks>
internal sealed class RestartNotifier : IDisposable
{
    // The sizes of szTip, szInfoTitle and szInfo, less the terminating null:
    // https://learn.microsoft.com/windows/win32/api/shellapi/ns-shellapi-notifyicondataw
    private const int MaximumTip = 127;
    private const int MaximumTitle = 63;
    private const int MaximumMessage = 255;

    // https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-flashwinfo
    private const uint FlashwTray = 0x00000002;
    private const uint FlashwTimerNoForeground = 0x0000000C;

    private readonly Dictionary<object, System.Windows.Forms.NotifyIcon> _icons = [];
    private System.Drawing.Icon? _image;

    /// <summary>Shows a notification, in place of the one <paramref name="key"/> already had.</summary>
    /// <param name="key">What the notification is about: one icon at most for each.</param>
    /// <param name="onClick">Runs once, on a click on the notification or on its icon.</param>
    public void Show(object key, string title, string message, Action onClick)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(onClick);

        Clear(key);
        try
        {
            _image ??= System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
            var icon = new System.Windows.Forms.NotifyIcon { Icon = _image, Text = Cut(title, MaximumTip) };
            _icons[key] = icon;

            void Clicked()
            {
                // A balloon's click can be followed by its icon's: only the first one counts.
                if (_icons.TryGetValue(key, out var current) && ReferenceEquals(current, icon))
                {
                    Clear(key);
                    onClick();
                }
            }

            icon.BalloonTipClicked += (_, _) => Clicked();
            icon.MouseClick += (_, e) =>
            {
                if (e.Button == System.Windows.Forms.MouseButtons.Left)
                {
                    Clicked();
                }
            };

            icon.Visible = true;
            // The timeout is ignored since Windows Vista; the accessibility settings decide.
            icon.ShowBalloonTip(0, Cut(title, MaximumTitle), Cut(message, MaximumMessage), System.Windows.Forms.ToolTipIcon.None);
        }
        catch (Exception ex)
        {
            // A notification that cannot be shown must not cost the window: the tab says the same.
            ProbeLog.Write("notice", $"Notification failed: {ex.GetType().Name} 0x{ex.HResult:X8} {ex.Message}");
            Clear(key);
        }
    }

    /// <summary>Takes back the notification of <paramref name="key"/>, if there is one.</summary>
    public void Clear(object key)
    {
        if (_icons.Remove(key, out var icon))
        {
            icon.Visible = false;
            icon.Dispose();
        }
    }

    public void Dispose()
    {
        foreach (var key in _icons.Keys.ToList())
        {
            Clear(key);
        }

        _image?.Dispose();
        _image = null;
    }

    /// <summary>Flashes the taskbar button of <paramref name="window"/> until it comes forward:
    /// Windows may keep the notification itself out of sight.</summary>
    public static void Flash(System.Windows.Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        var info = new FlashInfo
        {
            Size = (uint)Marshal.SizeOf<FlashInfo>(),
            Window = new WindowInteropHelper(window).Handle,
            Flags = FlashwTray | FlashwTimerNoForeground,
            Count = uint.MaxValue,
        };
        _ = FlashWindowEx(ref info);
    }

    private static string Cut(string text, int maximum) =>
        text.Length <= maximum ? text : string.Concat(text.AsSpan(0, maximum - 1), "…");

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FlashWindowEx(ref FlashInfo info);

    [StructLayout(LayoutKind.Sequential)]
    private struct FlashInfo
    {
        public uint Size;
        public nint Window;
        public uint Flags;
        public uint Count;
        public uint Timeout;
    }
}
