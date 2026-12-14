using SunshineHelper.Application.Settings;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>Why something failed, as a key in the language files: the person reads a plain
/// sentence, never the text of the exception (docs/regras/mensagens-ao-usuario.md).</summary>
public static class FailureCause
{
    public const string Access = "Cause.Access";
    public const string DiskFull = "Cause.DiskFull";
    public const string File = "Cause.File";
    public const string Windows = "Cause.Windows";
    public const string InvalidValue = "Cause.InvalidValue";
    public const string Unknown = "Cause.Unknown";

    private const int DiskFullResult = unchecked((int)0x80070070);
    private const int HandleDiskFullResult = unchecked((int)0x80070027);

    public static string Key(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);

        return error switch
        {
            UnauthorizedAccessException or System.Security.SecurityException => Access,
            IOException { HResult: DiskFullResult or HandleDiskFullResult } => DiskFull,
            IOException => File,
            System.ComponentModel.Win32Exception => Windows,
            SettingsRejectedException => InvalidValue,
            _ => Unknown,
        };
    }
}
