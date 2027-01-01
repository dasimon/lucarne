using System.Windows;

namespace Lucarne.App.Controls;

/// <summary>
/// The two texts of a connection row: the name first, and the host in whatever the name leaves.
///
/// Two star columns gave the host its share whether or not it had anything to say, and a 300 px pane
/// then read "SRV-…" beside an empty column. Here the name takes the width it needs; the host is
/// shown whole, or trimmed while at least <see cref="MinimumHostWidth"/> is left, or not at all:
/// "192.…" identifies no machine, and the row's tooltip has the full address.
/// </summary>
/// <remarks>Expects exactly two children, the name then the host. A collapsed host takes no width.</remarks>
internal sealed class NameHostPanel : System.Windows.Controls.Panel
{
    /// <summary>The least a trimmed host may be given, its left margin included.</summary>
    private const double MinimumHostWidth = 72;

    public NameHostPanel()
    {
        // A host that does not fit is arranged past the right edge, where this clip removes it.
        ClipToBounds = true;
    }

    protected override System.Windows.Size MeasureOverride(System.Windows.Size availableSize)
    {
        var name = InternalChildren[0];
        var host = InternalChildren[1];

        name.Measure(availableSize);
        host.Measure(new System.Windows.Size(double.PositiveInfinity, availableSize.Height));

        var room = Math.Max(0, availableSize.Width - name.DesiredSize.Width);
        if (host.DesiredSize.Width > room)
        {
            host.Measure(new System.Windows.Size(room >= MinimumHostWidth ? room : 0, availableSize.Height));
        }

        return new System.Windows.Size(
            Math.Min(availableSize.Width, name.DesiredSize.Width + host.DesiredSize.Width),
            Math.Max(name.DesiredSize.Height, host.DesiredSize.Height));
    }

    protected override System.Windows.Size ArrangeOverride(System.Windows.Size finalSize)
    {
        var name = InternalChildren[0];
        var host = InternalChildren[1];

        var nameWidth = Math.Min(name.DesiredSize.Width, finalSize.Width);
        name.Arrange(new Rect(0, 0, nameWidth, finalSize.Height));

        var room = finalSize.Width - nameWidth;
        var hostWidth = host.DesiredSize.Width;
        var fits = hostWidth > 0 && hostWidth <= room + 0.5;
        host.Arrange(new Rect(fits ? finalSize.Width - hostWidth : finalSize.Width, 0, hostWidth, finalSize.Height));

        return finalSize;
    }
}
