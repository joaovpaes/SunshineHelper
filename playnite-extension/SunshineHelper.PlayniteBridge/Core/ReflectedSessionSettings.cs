using System;
using System.Reflection;

namespace SunshineHelper.PlayniteBridge;

/// <summary>
/// Reaches Playnite's live options by their public names (E12c). The SDK only reads them (spike S2, ADR 0034), and the
/// SDK's settings object wraps the real one in a private field; the real one is public as
/// <c>Playnite.PlayniteApplication.Current.AppSettings</c> (Playnite 10.67 source). Only public members are used and
/// every type is checked: when Playnite renames or retypes one, the read fails and the extension changes nothing.
/// </summary>
internal sealed class ReflectedSessionSettings : IPlayniteSessionSettings
{
    private readonly Func<object?> _appSettings;
    private readonly Func<bool> _getMusicMuted;
    private readonly Action<bool> _setMusicMuted;

    /// <param name="appSettings">Playnite's <c>PlayniteSettings</c> object, or null when it cannot be found.</param>
    /// <param name="getMusicMuted">The SDK's <c>IFullscreenSettingsAPI.IsMusicMuted</c> (official, read and write).</param>
    public ReflectedSessionSettings(Func<object?> appSettings, Func<bool> getMusicMuted, Action<bool> setMusicMuted)
    {
        _appSettings = appSettings ?? throw new ArgumentNullException(nameof(appSettings));
        _getMusicMuted = getMusicMuted ?? throw new ArgumentNullException(nameof(getMusicMuted));
        _setMusicMuted = setMusicMuted ?? throw new ArgumentNullException(nameof(setMusicMuted));
    }

    public bool MusicMuted
    {
        get => Guard(_getMusicMuted, fallback: false);
        set => Guard(() => { _setMusicMuted(value); return true; }, fallback: false);
    }

    /// <summary>Finds <c>Playnite.PlayniteApplication.Current.AppSettings</c> among the loaded assemblies; null when
    /// it is not there (another Playnite version, or a test).</summary>
    public static object? FindPlayniteAppSettings()
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetName().Name != "Playnite")
            {
                continue;
            }

            object? app = assembly.GetType("Playnite.PlayniteApplication")
                ?.GetProperty("Current", BindingFlags.Public | BindingFlags.Static)
                ?.GetValue(null);
            return app?.GetType().GetProperty("AppSettings", BindingFlags.Public | BindingFlags.Instance)?.GetValue(app);
        }

        return null;
    }

    public bool TryRead(out SessionValues values)
    {
        values = default;
        Parts? parts = Find();
        if (parts is null)
        {
            return false;
        }

        SessionValues? read = Guard<SessionValues?>(() => new SessionValues(
            (bool)parts.Minimize.GetValue(parts.Fullscreen)!,
            Convert.ToInt32(parts.AfterClose.GetValue(parts.Settings), System.Globalization.CultureInfo.InvariantCulture),
            (bool)parts.Shutdown.GetValue(parts.Clients)!), fallback: null);
        if (read is null || !SessionValues.IsValidAfterGameClose(read.Value.AfterGameClose))
        {
            return false;
        }

        values = read.Value;
        return true;
    }

    public bool TryWrite(SessionValues values)
    {
        Parts? parts = Find();
        if (parts is null || !SessionValues.IsValidAfterGameClose(values.AfterGameClose))
        {
            return false;
        }

        return Guard(() =>
        {
            parts.Minimize.SetValue(parts.Fullscreen, values.MinimizeAfterGameStartup);
            parts.AfterClose.SetValue(parts.Settings, Enum.ToObject(parts.AfterClose.PropertyType, values.AfterGameClose));
            parts.Shutdown.SetValue(parts.Clients, values.ShutdownClients);
            return true;
        }, fallback: false);
    }

    private Parts? Find() => Guard(() =>
    {
        object? settings = _appSettings();
        if (settings is null)
        {
            return null;
        }

        PropertyInfo? afterClose = Writable(settings, "AfterGameClose");
        object? fullscreen = Value(settings, "Fullscreen");
        object? clients = Value(settings, "ClientAutoShutdown");
        PropertyInfo? minimize = fullscreen is null ? null : Writable(fullscreen, "MinimizeAfterGameStartup");
        PropertyInfo? shutdown = clients is null ? null : Writable(clients, "ShutdownClients");

        bool shapeIsKnown = afterClose is { PropertyType.IsEnum: true }
            && minimize?.PropertyType == typeof(bool)
            && shutdown?.PropertyType == typeof(bool);
        return shapeIsKnown ? new Parts(settings, fullscreen!, clients!, afterClose!, minimize!, shutdown!) : null;
    }, fallback: null);

    private static PropertyInfo? Writable(object owner, string name)
    {
        PropertyInfo? property = owner.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        return property is { CanRead: true, CanWrite: true } && property.GetSetMethod() is not null ? property : null;
    }

    private static object? Value(object owner, string name) =>
        owner.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance)?.GetValue(owner);

    // Reflection into another program's types: any of these means "not the shape we know", never a crash in Playnite.
    private static T Guard<T>(Func<T> action, T fallback)
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ex is TargetInvocationException or ArgumentException or InvalidCastException
            or MemberAccessException or AmbiguousMatchException or InvalidOperationException
            or OverflowException or FormatException)
        {
            return fallback;
        }
    }

    private sealed class Parts
    {
        public Parts(object settings, object fullscreen, object clients, PropertyInfo afterClose, PropertyInfo minimize, PropertyInfo shutdown)
        {
            Settings = settings;
            Fullscreen = fullscreen;
            Clients = clients;
            AfterClose = afterClose;
            Minimize = minimize;
            Shutdown = shutdown;
        }

        public object Settings { get; }

        public object Fullscreen { get; }

        public object Clients { get; }

        public PropertyInfo AfterClose { get; }

        public PropertyInfo Minimize { get; }

        public PropertyInfo Shutdown { get; }
    }
}
