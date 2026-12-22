using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace SunshineHelper.App.Tests.Rendering;

/// <summary>
/// E37c (ADR 0048, L2): the rules of the Sunrise DS that a machine can read from the laid-out visual tree.
/// Each rule returns one line per element that breaks it (empty = the screen is fine). The tree is laid out but
/// never shown, so "visible" here means "no element up the tree is collapsed or hidden".
/// </summary>
internal static class VisualRules
{
    /// <summary>Smallest touch/click target of the app (px); the overlay asks for 48.</summary>
    public const double MinimumTarget = 44;

    public const double OverlayMinimumTarget = 48;

    /// <summary>Smallest text size of the overlay, read from the sofa (px).</summary>
    public const double OverlayMinimumFont = 18;

    /// <summary>A button, a box or a slider the user points at (its inner parts, like the arrow of a combo box, are not).</summary>
    public static IReadOnlyList<string> SmallTargets(DependencyObject root, double minimum) =>
        [.. Targets(root).Where(c => c.ActualWidth < minimum - 0.5 || c.ActualHeight < minimum - 0.5).Select(Describe)];

    /// <summary>Every target needs a name a screen reader can say.</summary>
    public static IReadOnlyList<string> UnnamedTargets(DependencyObject root) =>
        [.. Targets(root).Where(c => string.IsNullOrWhiteSpace(UIElementAutomationPeer.CreatePeerForElement(c)?.GetName())).Select(Describe)];

    /// <summary>A text is cut when WPF clips it to its box (a text that does not fit its slot, one line or wrapped), when
    /// a box around it cuts its side, or when a one-line text ends in "…" (trimming).</summary>
    public static IReadOnlyList<string> ClippedTexts(DependencyObject root)
    {
        var found = new List<string>();
        foreach (var block in Shown(root).OfType<TextBlock>().Where(b => b.ActualWidth > 0 && b.Text.Length > 0))
        {
            bool cut = LayoutInformation.GetLayoutClip(block) is not null || CutByABoxAround(block);
            if (!cut && block.TextTrimming != TextTrimming.None && block.TextWrapping == TextWrapping.NoWrap)
            {
                var typeface = new Typeface(block.FontFamily, block.FontStyle, block.FontWeight, block.FontStretch);
                var text = new FormattedText(block.Text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, block.FontSize, Brushes.Black, 1.0);
                cut = text.WidthIncludingTrailingWhitespace > block.ActualWidth - block.Padding.Left - block.Padding.Right + 1;
            }

            if (cut)
            {
                found.Add(Describe(block));
            }
        }

        return found;
    }

    /// <summary>True when an element up the tree cuts the left or the right side of the text. A horizontal stack gives the
    /// text all the width it asks for, so the text itself is whole and the stack is what gets clipped. The search ends
    /// at a scroll area: what is out of its view can be reached.</summary>
    private static bool CutByABoxAround(TextBlock block)
    {
        var size = new Rect(0, 0, block.ActualWidth, block.ActualHeight);
        for (var parent = VisualTreeHelper.GetParent(block); parent is Visual box and not ScrollContentPresenter; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is FrameworkElement element && LayoutInformation.GetLayoutClip(element) is { } clip)
            {
                var text = block.TransformToAncestor(box).TransformBounds(size);
                if (text.Left < clip.Bounds.Left - 0.5 || text.Right > clip.Bounds.Right + 0.5)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public static IReadOnlyList<string> SmallFonts(DependencyObject root, double minimum) =>
        [.. Shown(root).OfType<TextBlock>().Where(b => b.ActualWidth > 0 && b.Text.Length > 0 && b.FontSize < minimum).Select(Describe)];

    /// <summary>Tab must never jump back up the screen: the next stop is not above the previous one unless it starts a new column.</summary>
    public static IReadOnlyList<string> FocusJumpsBack(FrameworkElement root)
    {
        var stops = Shown(root).OfType<Control>()
            .Where(c => c.IsTabStop && c.Focusable && c.IsEnabled && c.ActualWidth > 0 && c is not (ListBoxItem or ComboBoxItem) && !InsideTarget(c))
            .Select((c, order) => (Control: c, Order: order, Tab: KeyboardNavigation.GetTabIndex(c)))
            .OrderBy(s => s.Tab)
            .ThenBy(s => s.Order)
            .Select(s => (s.Control, Box: s.Control.TransformToAncestor(root).TransformBounds(new Rect(0, 0, s.Control.ActualWidth, s.Control.ActualHeight))))
            .ToList();

        var found = new List<string>();
        for (int i = 1; i < stops.Count; i++)
        {
            var (previous, before) = stops[i - 1];
            var (next, after) = stops[i];
            if (after.Bottom <= before.Top + 1 && after.Left < before.Right - 1)
            {
                found.Add($"Tab goes up from {Describe(previous)} to {Describe(next)}");
            }
        }

        return found;
    }

    public static string Describe(FrameworkElement element)
    {
        string label = element switch
        {
            TextBlock block => block.Text,
            ContentControl { Content: string content } => content,
            _ => string.Empty,
        };
        if (label.Length > 30)
        {
            label = label[..30] + "…";
        }

        string name = string.IsNullOrEmpty(element.Name) ? string.Empty : " #" + element.Name;
        return string.Create(CultureInfo.InvariantCulture, $"{element.GetType().Name}{name} '{label}' {element.ActualWidth:0}x{element.ActualHeight:0}");
    }

    /// <summary>Controls the user points at, shown, not nested in another target.</summary>
    private static IEnumerable<Control> Targets(DependencyObject root) =>
        Shown(root).OfType<Control>().Where(c => IsTargetType(c) && c.ActualWidth > 0 && !InsideTarget(c));

    private static bool IsTargetType(DependencyObject element) =>
        element is ButtonBase or System.Windows.Controls.ComboBox or TextBox or Slider or ListBoxItem
        && element is not (ScrollBar or RepeatButton);

    /// <summary>True when an ancestor is a button, a box or a slider (a list item may hold targets of its own).</summary>
    private static bool InsideTarget(DependencyObject element)
    {
        for (var parent = VisualTreeHelper.GetParent(element); parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is not ListBoxItem && IsTargetType(parent))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Every element under the root that no ancestor hides (collapsed or hidden).</summary>
    private static IEnumerable<FrameworkElement> Shown(DependencyObject root)
    {
        if (root is UIElement { Visibility: not Visibility.Visible })
        {
            yield break;
        }

        if (root is FrameworkElement element)
        {
            yield return element;
        }

        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            foreach (var child in Shown(VisualTreeHelper.GetChild(root, i)))
            {
                yield return child;
            }
        }
    }
}
