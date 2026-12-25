using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Application.Overlay;

namespace SunshineHelper.App;

/// <summary>The tabs made of quick actions, home and Problem: one row for each <see cref="OverlayItem"/>.</summary>
public partial class OverlayWindow
{
    private void RenderHome(OverlayModel model, OverlayView view)
    {
        AddHeader(Text("Overlay.Title"), view);
        AddStartNote(view.StartNote);
        AddNowPlaying(view.NowPlaying);

        foreach (var item in OverlayModel.ItemsOf(model.Screen).Where(model.IsVisible))
        {
            PanelHost.Children.Add(BuildRow(item, model, view));
        }

        AddNote(view);
        SetFooter(BuildFooter(model, view));
    }

    /// <summary>The Problem tab: restore the PC, make the diagnostic package and keep the evidence of a problem.</summary>
    private void RenderProblem(OverlayModel model, OverlayView view)
    {
        AddHeader(Text("Overlay.Problem.Title"), view);

        foreach (var item in OverlayModel.ItemsOf(OverlayScreen.Problem).Where(model.IsVisible))
        {
            PanelHost.Children.Add(BuildRow(item, model, view));
        }

        AddNote(view);
        SetFooter(BuildFooter(model, view));
    }

    private Border BuildRow(OverlayItem item, OverlayModel model, OverlayView view)
    {
        if (item == OverlayItem.OpenRtss)
        {
            return BuildRtssRow(model);
        }

        bool available = model.IsAvailable(item);
        bool selected = model.Selected == item;

        var texts = new StackPanel();
        texts.Children.Add(Block(Text("Overlay.Item." + item), FS.Item, _text, bold: true));
        texts.Children.Add(Block(Description(item, model, view), FS.Body, _dim));

        var content = new DockPanel();
        // Restore is only unavailable once it was done, and End session says why under its name: neither is something to come.
        if (!available && item is not (OverlayItem.Restore or OverlayItem.EndSession))
        {
            var badge = Badge(Text("Overlay.Soon"), _info, new Thickness(0));
            DockPanel.SetDock(badge, Dock.Right);
            content.Children.Add(badge);
        }

        content.Children.Add(texts);

        return RowCard(content, selected, available, ItemIcon(item), danger: item is OverlayItem.CloseGame or OverlayItem.EndSession or OverlayItem.Restore);
    }

    /// <summary>"Close the game" says which game when the overlay knows it; "End session" says why it cannot work.</summary>
    private string Description(OverlayItem item, OverlayModel model, OverlayView view) => item switch
    {
        OverlayItem.CloseGame when view.NowPlaying?.Game is { Name: var game } => game,
        OverlayItem.EndSession when model.Restored => Text("Overlay.Item.EndSession.Restored"),
        OverlayItem.EndSession when model.CanEndSession == false => Text("Overlay.Item.EndSession.Unavailable"),
        _ => Text("Overlay.Item." + item + ".Description"),
    };

    private static string ItemIcon(OverlayItem item) => item switch
    {
        OverlayItem.BackToPlaynite => "Icon.Library",
        OverlayItem.CloseGame => "Icon.Power",
        OverlayItem.EndSession => "Icon.Tv",
        OverlayItem.DesktopMode => "Icon.DesktopTower",
        OverlayItem.Package => "Icon.Log",
        OverlayItem.MarkProblem => "Icon.Shield",
        _ => "Icon.History",
    };

    /// <summary>The hints of a screen with quick actions, in the footer: nothing while a question is up or an action runs.</summary>
    private WrapPanel BuildFooter(OverlayModel model, OverlayView view)
    {
        var hints = Hints();
        if (model.Confirming || model.ConfirmingCloseGame || model.ConfirmingEndSession || model.ConfirmingDesktopMode || view.Busy)
        {
            return hints;
        }

        if (model.Selected is not null)
        {
            hints.Children.Add(Hint("A", _ok, Text(model.Selected == OverlayItem.OpenRtss ? "Overlay.Hint.OpenRtss" : "Overlay.Hint.Select")));
        }

        hints.Children.Add(Hint("B", _danger, Text(model.Screen == OverlayScreen.Home ? "Overlay.Hint.Close" : "Overlay.Hint.Back")));
        return hints;
    }
}
