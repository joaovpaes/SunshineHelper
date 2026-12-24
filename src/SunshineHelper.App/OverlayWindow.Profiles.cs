using System.Globalization;
using System.Windows.Controls;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Overlay;

namespace SunshineHelper.App;

/// <summary>The Profiles tab (docs/adr/0018-trocar-perfil-no-meio-da-sessao.md): one row for each profile, with what it asks
/// for.</summary>
public partial class OverlayWindow
{
    private void RenderProfiles(ProfilesModel profiles, OverlayView view)
    {
        AddHeader(Text("Overlay.Profiles.Title"), view);

        var entries = profiles.Entries;
        if (entries.Count == 0 && profiles.NewProfileDevice is null)
        {
            PanelHost.Children.Add(BuildNote(Text("Overlay.Profiles.None"), OverlayNoteKind.Info));
        }

        for (int i = 0; i < entries.Count; i++)
        {
            PanelHost.Children.Add(BuildProfileRow(entries[i], i == profiles.SelectedIndex));
        }

        if (profiles.NewProfileDevice is { } device)
        {
            PanelHost.Children.Add(BuildNewProfileRow(device, profiles.IsCreateSelected));
        }

        AddNote(view);

        var hints = Hints();
        if (!view.Busy)
        {
            if (profiles.IsCreateSelected)
            {
                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.CreateProfile")));
            }
            else if (entries.Count > 0)
            {
                hints.Children.Add(Hint("A", _ok, Text("Overlay.Hint.Apply")));
            }

            hints.Children.Add(Hint("B", _danger, Text("Overlay.Hint.Back")));
        }

        SetFooter(hints);
    }

    private Border BuildProfileRow(ProfileEntry entry, bool selected)
    {
        var texts = new StackPanel();
        texts.Children.Add(Block(entry.Profile.Name, FS.Item, _text));
        texts.Children.Add(Block(entry.IsActive ? Text("Overlay.Profiles.InUse") : Summary(entry.Profile), FS.Body, _dim));

        var tags = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = System.Windows.VerticalAlignment.Center };
        if (entry.IsActive)
        {
            tags.Children.Add(Badge(Text("Overlay.Profiles.Active"), _ok, Mar(8, 0, 0, 0)));
        }

        if (entry.IsForThisDevice)
        {
            tags.Children.Add(Badge(Text("Overlay.Profiles.ForDevice"), _accent, Mar(8, 0, 0, 0)));
        }

        var content = new DockPanel();
        DockPanel.SetDock(tags, Dock.Right);
        content.Children.Add(tags);
        content.Children.Add(texts);

        return RowCard(content, selected, available: true, "Icon.Devices");
    }

    /// <summary>The values a profile asks for, in one line.</summary>
    private string Summary(Domain.Settings.ClientProfile profile)
    {
        var display = profile.Display;

        string resolution = display.Resolution.Mode switch
        {
            Domain.Settings.ProfileValueMode.Fixed when display.Resolution.FixedValue is { } fixedValue => ResolutionText(fixedValue),
            Domain.Settings.ProfileValueMode.FollowClient => Text("Overlay.Summary.Res.Follow"),
            _ => Text("Overlay.Summary.Res.Keep"),
        };

        string hdr = display.Hdr.Mode switch
        {
            Domain.Settings.ProfileValueMode.Fixed => Text(display.Hdr.FixedValue ? "Overlay.Summary.Hdr.On" : "Overlay.Summary.Hdr.Off"),
            Domain.Settings.ProfileValueMode.FollowClient => Text("Overlay.Summary.Hdr.Follow"),
            _ => Text("Overlay.Summary.Hdr.Keep"),
        };

        string fps = display.FpsLimit.Mode switch
        {
            Domain.Settings.ProfileValueMode.Fixed => Fill("Overlay.Summary.Fps.Fixed", display.FpsLimit.FixedValue.ToString(CultureInfo.InvariantCulture)),
            Domain.Settings.ProfileValueMode.FollowClient => Text("Overlay.Summary.Fps.Follow"),
            _ => Text("Overlay.Summary.Fps.Keep"),
        };

        return resolution + " · " + hdr + " · " + fps;
    }
}
