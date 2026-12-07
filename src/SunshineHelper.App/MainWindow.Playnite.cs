using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Infrastructure.Playnite;

namespace SunshineHelper.App;

/// <summary>
/// The "Playnite extension" section of the General screen
/// (docs/adr/0022-nome-do-jogo-pela-extensao-do-playnite.md): the folder of Playnite's data,
/// install or update, and remove. The rules live in <see cref="PlayniteExtensionService"/>
/// (tested); this file only draws the state and reacts to the buttons.
/// </summary>
public partial class MainWindow
{
    private static readonly string _playniteSource = Path.Combine(AppContext.BaseDirectory, "playnite-extension", PlayniteExtensionService.FolderName);

    private readonly PlayniteExtensionService _playnite = new(new FilePlayniteFiles(), _playniteSource);

    private void FillPlaynite(AppSettings current)
    {
        string? folder = current.Playnite.Folder
            ?? _playnite.SuggestFolder(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
        PlayniteFolderBox.Text = folder ?? string.Empty;
        RefreshPlaynite();
    }

    private void OnPlayniteFolderChanged(object sender, TextChangedEventArgs e)
    {
        if (!_loadingGeneral)
        {
            RefreshPlaynite();
        }
    }

    private void OnPlayniteBrowse(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = Text("General.Playnite.BrowseTitle") };
        if (Directory.Exists(PlayniteFolderBox.Text.Trim()))
        {
            dialog.InitialDirectory = PlayniteFolderBox.Text.Trim();
        }

        if (dialog.ShowDialog(this) == true)
        {
            PlayniteFolderBox.Text = dialog.FolderName;
        }
    }

    /// <summary>Looks at the folder in the box and sets the text and the buttons.</summary>
    private void RefreshPlaynite()
    {
        PlayniteExtensionState state = _playnite.GetState(PlayniteFolderBox.Text);
        PlayniteStatus.Text = Text("General.Playnite.State." + state.ToString());
        PlayniteInstallButton.Content = Text(state == PlayniteExtensionState.Outdated
            ? "General.Playnite.Update"
            : "General.Playnite.Install");
        PlayniteInstallButton.IsEnabled = state is PlayniteExtensionState.NotInstalled or PlayniteExtensionState.Outdated;
        PlayniteRemoveButton.IsEnabled = state is PlayniteExtensionState.Installed or PlayniteExtensionState.Outdated;
    }

    private void OnPlayniteInstall(object sender, RoutedEventArgs e) => _host.Fire(OnPlayniteInstallAsync(sender, e), "ui", "OnPlayniteInstall");


    private async Task OnPlayniteInstallAsync(object sender, RoutedEventArgs e)
    {
        string folder = PlayniteFolderBox.Text.Trim().Trim('"');
        PlayniteExtensionResult result = _playnite.Install(folder);
        if (result.Outcome == PlayniteExtensionOutcome.Done)
        {
            // The folder is remembered only once the extension is in it.
            await TrySaveAsync(settings => settings with { Playnite = settings.Playnite with { Folder = folder } });
        }

        GeneralMessage.Text = PlayniteMessage(result, install: true);
        RefreshPlaynite();
    }

    private void OnPlayniteRemove(object sender, RoutedEventArgs e)
    {
        PlayniteExtensionResult result = _playnite.Remove(PlayniteFolderBox.Text);
        GeneralMessage.Text = PlayniteMessage(result, install: false);
        RefreshPlaynite();
    }

    private string PlayniteMessage(PlayniteExtensionResult result, bool install) => result.Outcome switch
    {
        PlayniteExtensionOutcome.Done => Text(install ? "General.Playnite.Done.Installed" : "General.Playnite.Done.Removed"),
        PlayniteExtensionOutcome.Failed => string.Format(CultureInfo.CurrentCulture, Text("General.Playnite.Error"), result.Error),
        _ => Text("General.Playnite.State." + result.State.ToString()),
    };
}
