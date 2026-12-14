using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.Application.Playnite;

/// <summary>Where the Playnite extension stands for the folder the person chose.</summary>
public enum PlayniteExtensionState
{
    /// <summary>No folder given.</summary>
    FolderNotSet,

    /// <summary>The folder is not Playnite's data folder (no <c>config.json</c>, no <c>library</c>).</summary>
    FolderInvalid,

    /// <summary>The extension's files are not next to the app (they come in the zip).</summary>
    SourceMissing,

    /// <summary>Not installed in that Playnite.</summary>
    NotInstalled,

    /// <summary>Installed, same version as the app's copy.</summary>
    Installed,

    /// <summary>Installed, but the app brings another version.</summary>
    Outdated,

    /// <summary>A folder with the extension's name exists but it is not this extension: the app
    /// never touches it.</summary>
    NotOurs,
}

/// <summary>How an install or remove went.</summary>
public enum PlayniteExtensionOutcome
{
    Done,

    /// <summary>Nothing was done because of the state (see <see cref="PlayniteExtensionResult.State"/>).</summary>
    Refused,

    /// <summary>The disk refused (see <see cref="PlayniteExtensionResult.Error"/>).</summary>
    Failed,
}

/// <summary>The outcome and the state afterwards.</summary>
public sealed record PlayniteExtensionResult(PlayniteExtensionOutcome Outcome, PlayniteExtensionState State, string? Error = null, string? CauseKey = null);

/// <summary>The few disk operations the service needs, behind an interface so the rules are
/// tested without a disk.</summary>
public interface IPlayniteFiles
{
    bool DirectoryExists(string path);

    bool FileExists(string path);

    /// <summary>The text of a file, or null when it is missing or cannot be read.</summary>
    string? ReadText(string path);

    /// <summary>Makes <paramref name="destination"/> a copy of <paramref name="source"/>, replacing
    /// what was there.</summary>
    void ReplaceDirectory(string source, string destination);

    void DeleteDirectory(string path);
}

/// <summary>
/// Installs, updates and removes the Playnite extension in a Playnite folder
/// (docs/adr/0022-nome-do-jogo-pela-extensao-do-playnite.md, section 3). It only ever writes to
/// <c>&lt;folder&gt;\Extensions\SunshineHelper.PlayniteBridge</c>, only in a folder that looks like
/// Playnite's data folder, and never in a folder of that name that is not this extension.
/// </summary>
public sealed class PlayniteExtensionService
{
    /// <summary>The extension's folder name, here and in Playnite's <c>Extensions</c>.</summary>
    public const string FolderName = "SunshineHelper.PlayniteBridge";

    /// <summary>The <c>Id</c> in the extension's <c>extension.yaml</c>.</summary>
    public const string ExtensionId = "SunshineHelper_PlayniteBridge";

    private const string ManifestName = "extension.yaml";

    private readonly IPlayniteFiles _files;
    private readonly string _sourceFolder;

    /// <param name="files">The disk.</param>
    /// <param name="sourceFolder">The extension's folder as it comes with the app
    /// (<c>playnite-extension\SunshineHelper.PlayniteBridge</c> next to the executable).</param>
    public PlayniteExtensionService(IPlayniteFiles files, string sourceFolder)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceFolder);

        _files = files;
        _sourceFolder = sourceFolder;
    }

    /// <summary>The usual place of the installed Playnite's data, when it is there; null otherwise
    /// (the portable version can be anywhere: the person picks the folder).</summary>
    public string? SuggestFolder(string appDataPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appDataPath);

        string folder = Path.Combine(appDataPath, "Playnite");
        return LooksLikePlaynite(folder) ? folder : null;
    }

    public PlayniteExtensionState GetState(string? folder)
    {
        string? usable = Check(folder, out PlayniteExtensionState problem);
        if (usable is null)
        {
            return problem;
        }

        string target = TargetOf(usable);
        if (!_files.DirectoryExists(target))
        {
            return _files.FileExists(Path.Combine(_sourceFolder, ManifestName)) ? PlayniteExtensionState.NotInstalled : PlayniteExtensionState.SourceMissing;
        }

        string? installed = _files.ReadText(Path.Combine(target, ManifestName));
        if (!string.Equals(ValueOf(installed, "Id"), ExtensionId, StringComparison.Ordinal))
        {
            return PlayniteExtensionState.NotOurs;
        }

        string? bundled = _files.ReadText(Path.Combine(_sourceFolder, ManifestName));
        if (bundled is null)
        {
            return PlayniteExtensionState.SourceMissing;
        }

        return string.Equals(ValueOf(installed, "Version"), ValueOf(bundled, "Version"), StringComparison.Ordinal)
            ? PlayniteExtensionState.Installed
            : PlayniteExtensionState.Outdated;
    }

    /// <summary>Installs or updates the extension.</summary>
    public PlayniteExtensionResult Install(string? folder)
    {
        PlayniteExtensionState state = GetState(folder);
        if (state is not (PlayniteExtensionState.NotInstalled or PlayniteExtensionState.Installed or PlayniteExtensionState.Outdated))
        {
            return new PlayniteExtensionResult(PlayniteExtensionOutcome.Refused, state);
        }

        try
        {
            _files.ReplaceDirectory(_sourceFolder, TargetOf(Check(folder, out _)!));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new PlayniteExtensionResult(PlayniteExtensionOutcome.Failed, GetState(folder), ex.Message, FailureCause.Key(ex));
        }

        return new PlayniteExtensionResult(PlayniteExtensionOutcome.Done, GetState(folder));
    }

    /// <summary>Removes the extension (only when it is this one).</summary>
    public PlayniteExtensionResult Remove(string? folder)
    {
        PlayniteExtensionState state = GetState(folder);
        if (state is not (PlayniteExtensionState.Installed or PlayniteExtensionState.Outdated))
        {
            return new PlayniteExtensionResult(PlayniteExtensionOutcome.Refused, state);
        }

        try
        {
            _files.DeleteDirectory(TargetOf(Check(folder, out _)!));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new PlayniteExtensionResult(PlayniteExtensionOutcome.Failed, GetState(folder), ex.Message, FailureCause.Key(ex));
        }

        return new PlayniteExtensionResult(PlayniteExtensionOutcome.Done, GetState(folder));
    }

    private static string TargetOf(string folder) => Path.Combine(folder, "Extensions", FolderName);

    /// <summary>The trimmed folder when it is usable; otherwise null, with the reason in <paramref name="problem"/>.</summary>
    private string? Check(string? folder, out PlayniteExtensionState problem)
    {
        problem = PlayniteExtensionState.FolderNotSet;
        if (string.IsNullOrWhiteSpace(folder))
        {
            return null;
        }

        string trimmed = folder.Trim().Trim('"');
        if (!Path.IsPathFullyQualified(trimmed) || !LooksLikePlaynite(trimmed))
        {
            problem = PlayniteExtensionState.FolderInvalid;
            return null;
        }

        return trimmed;
    }

    private bool LooksLikePlaynite(string folder) =>
        _files.DirectoryExists(folder)
        && (_files.FileExists(Path.Combine(folder, "config.json")) || _files.DirectoryExists(Path.Combine(folder, "library")));

    /// <summary>The value of a top-level <c>Key: value</c> line of the manifest, or null.</summary>
    private static string? ValueOf(string? manifest, string key)
    {
        if (manifest is null)
        {
            return null;
        }

        string prefix = key + ":";
        foreach (string line in manifest.Split('\n'))
        {
            string text = line.Trim();
            if (text.StartsWith(prefix, StringComparison.Ordinal))
            {
                return text[prefix.Length..].Trim().Trim('"', '\'');
            }
        }

        return null;
    }
}
