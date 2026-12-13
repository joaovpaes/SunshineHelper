using System.Windows;
using System.Windows.Shapes;
using Key = System.Windows.Input.Key;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Path = System.Windows.Shapes.Path;

namespace SunshineHelper.App;

/// <summary>The app's own confirmation (protótipo, tela 16): a question over a veil, inside the
/// window. The destructive action is on the right and the focus starts on the safe one.</summary>
public partial class MainWindow
{
    private TaskCompletionSource<bool>? _modal;

    private Task<bool> ConfirmAsync(string icon, string title, string text, string confirm, string cancel)
    {
        // Only one question at a time: an earlier one still open counts as "no".
        CloseModal(false);

        var answer = new TaskCompletionSource<bool>();
        _modal = answer;
        ModalIconTile.SetResourceReference(StyleProperty, "Tile.Danger");
        ModalIcon.SetResourceReference(Path.DataProperty, icon);
        ModalIcon.SetResourceReference(Shape.FillProperty, "Brush.Danger");
        ModalTitle.Text = title;
        ModalText.Text = text;
        ModalConfirmButton.Content = confirm;
        ModalCancelButton.Content = cancel;
        ModalLayer.Visibility = Visibility.Visible;
        ModalCancelButton.Focus();
        return answer.Task;
    }

    private void CloseModal(bool confirmed)
    {
        ModalLayer.Visibility = Visibility.Collapsed;
        var pending = _modal;
        _modal = null;
        pending?.TrySetResult(confirmed);
    }

    private void OnModalConfirm(object sender, RoutedEventArgs e) => CloseModal(true);

    private void OnModalCancel(object sender, RoutedEventArgs e) => CloseModal(false);

    private void OnModalKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            CloseModal(false);
        }
    }
}
