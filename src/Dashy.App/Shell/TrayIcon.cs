using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Dashy.App.Shell;

internal sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly ToolStripMenuItem _startup;
    private readonly IntPtr _image;

    public TrayIcon(Func<bool> isStartupEnabled)
    {
        _startup = new ToolStripMenuItem(Strings.StartWithWindows, null, (_, _) => StartupToggled?.Invoke(this, EventArgs.Empty));
        var menu = new ContextMenuStrip();
        menu.Items.Add(Strings.OpenSettings, null, (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add(Strings.CenterNotch, null, (_, _) => CenterRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add(_startup);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Strings.Exit, null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));
        menu.Opening += (_, _) => _startup.Checked = isStartupEnabled();

        _image = DrawImage();
        _icon = new NotifyIcon { Text = "Dashy", Icon = Icon.FromHandle(_image), ContextMenuStrip = menu, Visible = true };
        _icon.DoubleClick += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? SettingsRequested;

    public event EventHandler? CenterRequested;

    public event EventHandler? StartupToggled;

    public event EventHandler? ExitRequested;

    public void Warn(string message) => _icon.ShowBalloonTip(5000, "Dashy", message, ToolTipIcon.Warning);

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
        DestroyIcon(_image);
    }

    /// <summary>A small notch hanging from a line, readable on light and dark taskbars.</summary>
    private static IntPtr DrawImage()
    {
        using var bitmap = new Bitmap(32, 32);
        using var graphics = Graphics.FromImage(bitmap);
        using var fill = new SolidBrush(Color.FromArgb(0x2F, 0xBF, 0x8C));
        using var notch = new GraphicsPath();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        notch.AddLine(5, 7, 27, 7);
        notch.AddArc(17, 13, 10, 10, 0, 90);
        notch.AddArc(5, 13, 10, 10, 90, 90);
        notch.CloseFigure();
        graphics.FillRectangle(fill, 1, 6, 30, 3);
        graphics.FillPath(fill, notch);
        return bitmap.GetHicon();
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr icon);
}
