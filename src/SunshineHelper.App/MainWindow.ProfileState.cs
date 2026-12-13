using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SunshineHelper.Domain.Settings;
using Control = System.Windows.Controls.Control;
using TextBox = System.Windows.Controls.TextBox;

namespace SunshineHelper.App;

/// <summary>What the editor shows about edits not saved yet (protótipo, telas 13 to 16): the
/// chip, "Save", what is wrong and the questions before losing or deleting something. The rules
/// are <see cref="ProfileEditorState"/> and <see cref="ProfileRemoval"/>.</summary>
public partial class MainWindow
{
    /// <summary>The default switch as it was filled; the other fields are in <c>_shownInput</c>.</summary>
    private bool _shownDefault;

    /// <summary>A new profile that opened already filled: it can be saved before any edit.</summary>
    private bool _unsavedCopy;

    private bool HasUnsavedProfileEdits => IsEditingProfile && EditorState().IsDirty;

    private ProfileEditorState EditorState() => ProfileEditorState.Evaluate(
        ReadProfileForm(),
        DefaultProfileBox.IsChecked == true,
        _shownInput ?? new ProfileFormInput(),
        _shownDefault,
        _unsavedCopy);

    private void OnProfileTextEdited(object sender, TextChangedEventArgs e) => UpdateEditorState();

    private void OnProfileCheckEdited(object sender, RoutedEventArgs e) => UpdateEditorState();

    private void UpdateEditorState()
    {
        if (_loadingProfiles)
        {
            return;
        }

        UpdatePreview();
        var state = EditorState();
        UnsavedChip.Visibility = state.IsDirty ? Visibility.Visible : Visibility.Collapsed;
        SaveProfileButton.IsEnabled = state.CanSave;

        bool name = state.Errors.Contains(ProfileFormError.NameEmpty);
        bool resolution = state.Errors.Contains(ProfileFormError.ResolutionInvalid);
        bool fps = state.Errors.Contains(ProfileFormError.FpsInvalid);
        bool delay = state.Errors.Contains(ProfileFormError.DelayInvalid);
        ShowFieldError(ProfileNameBox, NameError, name, ProfileFormError.NameEmpty);
        ShowFieldError(ResolutionBox, ResolutionError, resolution, ProfileFormError.ResolutionInvalid);
        ShowFieldError(FpsBox, FpsError, fps, ProfileFormError.FpsInvalid);
        ShowFieldError(ProfileDelayBox, DelayError, delay, ProfileFormError.DelayInvalid);

        IdentityDot.Visibility = name ? Visibility.Visible : Visibility.Collapsed;
        ScreenDot.Visibility = resolution || fps ? Visibility.Visible : Visibility.Collapsed;
        BehaviorDot.Visibility = delay ? Visibility.Visible : Visibility.Collapsed;

        ToFixCallout.Visibility = state.Errors.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        ToFixText.Text = string.Join(Environment.NewLine, state.Errors.Select(error => Text(ErrorKey(error))));
    }

    private static string ErrorKey(ProfileFormError error) => error switch
    {
        ProfileFormError.NameEmpty => "Profiles.Error.Name",
        ProfileFormError.ResolutionInvalid => "Profiles.Error.Resolution",
        ProfileFormError.FpsInvalid => "Profiles.Error.Fps",
        _ => "Profiles.Error.Delay",
    };

    private static void ShowFieldError(TextBox box, ContentControl line, bool wrong, ProfileFormError error)
    {
        line.Visibility = wrong ? Visibility.Visible : Visibility.Collapsed;
        if (wrong)
        {
            line.SetResourceReference(ContentControl.ContentProperty, ErrorKey(error));
            box.SetResourceReference(Control.BorderBrushProperty, "Brush.Danger");
        }
        else
        {
            box.ClearValue(Control.BorderBrushProperty);
        }
    }

    /// <summary>True when there is nothing to lose, or the person says to lose it.</summary>
    private async Task<bool> MayLeaveEditorAsync() => !HasUnsavedProfileEdits || await ConfirmAsync(
        "Icon.Warning",
        Text("Profiles.Discard.Title"),
        Text("Profiles.Discard.Text"),
        Text("Profiles.Discard.Confirm"),
        Text("Profiles.Discard.Cancel"));

    private Task<bool> ConfirmDeleteAsync(ClientProfile profile, ProfileRemoval plan)
    {
        string devices = string.Join(", ", plan.Devices);
        bool many = plan.Devices.Count > 1;
        string key = plan.Devices.Count == 0 ? "Profiles.Delete.NoDevice"
            : plan.MovesTo is null ? many ? "Profiles.Delete.OrphanMany" : "Profiles.Delete.Orphan"
            : many ? "Profiles.Delete.MovesMany" : "Profiles.Delete.Moves";

        return ConfirmAsync(
            "Icon.Delete",
            string.Format(CultureInfo.CurrentCulture, Text("Profiles.Delete.Title"), profile.Name),
            string.Format(CultureInfo.CurrentCulture, Text(key), devices, plan.MovesTo),
            Text("Profiles.Delete.Confirm"),
            Text("Profiles.Cancel"));
    }
}
