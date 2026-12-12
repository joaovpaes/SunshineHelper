using System.IO;
using SunshineHelper.Application.Session;

namespace SunshineHelper.App.Services;

/// <summary>
/// The notification-area icon. WPF has no tray control of its own, so this wraps
/// <see cref="System.Windows.Forms.NotifyIcon"/>. Menu texts are looked up in the
/// string tables each time the menu opens, so they follow a language switch.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly System.Windows.Forms.NotifyIcon _icon;
    private readonly System.Windows.Forms.ToolStripMenuItem _openItem = new();
    private readonly System.Windows.Forms.ToolStripMenuItem _packageItem = new();
    private readonly System.Windows.Forms.ToolStripMenuItem _markItem = new();
    private readonly System.Windows.Forms.ToolStripMenuItem _exitItem = new();
    private readonly Func<bool> _markEnabled;
    private readonly Dictionary<TrayState, System.Drawing.Icon> _stateIcons = [];
    private TrayState _state = TrayState.Normal;

    /// <param name="markProblem">"Mark problem" (T3b); the item shows only while <paramref name="markEnabled"/> says
    /// the release switch is on, checked each time the menu opens.</param>
    public TrayIcon(Action open, Action createPackage, Action markProblem, Func<bool> markEnabled, Action exit)
    {
        _markEnabled = markEnabled;
        _openItem.Click += (_, _) => open();
        _packageItem.Click += (_, _) => createPackage();
        _markItem.Click += (_, _) => markProblem();
        _exitItem.Click += (_, _) => exit();

        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add(_openItem);
        menu.Items.Add(_packageItem);
        menu.Items.Add(_markItem);
        menu.Items.Add(_exitItem);
        menu.Opening += (_, _) => RefreshTexts();

        _icon = new System.Windows.Forms.NotifyIcon
        {
            Icon = StateIcon(TrayState.Normal),
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => open();
        RefreshTexts();
    }

    public void Dispose()
    {
        // Left visible, the icon would linger in the tray until the mouse passes over it.
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
        foreach (var icon in _stateIcons.Values)
        {
            icon.Dispose();
        }

        _openItem.Dispose();
        _packageItem.Dispose();
        _markItem.Dispose();
        _exitItem.Dispose();
    }

    /// <summary>A Windows notification with an Info icon, texts from the string tables.</summary>
    public void ShowInfo(string titleKey, string textKey) =>
        _icon.ShowBalloonTip(0, Text(titleKey), Text(textKey), System.Windows.Forms.ToolTipIcon.Info);

    /// <summary>A Windows notification from the tray icon, with texts from the string tables.</summary>
    public void ShowWarning(string titleKey, string textKey) =>
        _icon.ShowBalloonTip(0, Text(titleKey), Text(textKey), System.Windows.Forms.ToolTipIcon.Warning);

    /// <summary>Swaps the icon for the state (ADR 0060); does nothing while the state is the same,
    /// so the timer can call it every pass.</summary>
    public void SetState(TrayState state)
    {
        if (state == _state)
        {
            return;
        }

        _state = state;
        _icon.Icon = StateIcon(state);
    }

    private System.Drawing.Icon StateIcon(TrayState state)
    {
        if (!_stateIcons.TryGetValue(state, out var icon))
        {
            icon = LoadIcon("tray/tray-" + state switch
            {
                TrayState.Streaming => "transmitindo",
                TrayState.Attention => "atencao",
                TrayState.Error => "erro",
                _ => "normal",
            } + ".ico");
            _stateIcons[state] = icon;
        }

        return icon;
    }

    /// <summary>Loads the size that fits the current scale from an icon embedded in the assembly;
    /// falls back to the system icon so a resource problem can never keep the app out of the tray.</summary>
    private static System.Drawing.Icon LoadIcon(string asset)
    {
        try
        {
            var info = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/" + asset));
            if (info is not null)
            {
                using var stream = info.Stream;
                return new System.Drawing.Icon(stream, System.Windows.Forms.SystemInformation.SmallIconSize);
            }
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UriFormatException)
        {
            // Falls through to the system icon.
        }

        return System.Drawing.SystemIcons.Application;
    }

    private static string Text(string key) =>
        System.Windows.Application.Current.TryFindResource(key) as string ?? key;

    private void RefreshTexts()
    {
        _openItem.Text = Text("Tray.Open");
        _packageItem.Text = Text("Package.Generate");
        _markItem.Text = Text("Tray.MarkProblem");
        _markItem.Visible = _markEnabled();
        _exitItem.Text = Text("Tray.Exit");
        _icon.Text = Text("App.Title");
    }
}
