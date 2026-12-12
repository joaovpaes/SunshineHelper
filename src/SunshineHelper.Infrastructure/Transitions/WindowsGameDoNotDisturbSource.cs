using System.Security;
using Microsoft.Win32;
using SunshineHelper.Application.Transitions;

namespace SunshineHelper.Infrastructure.Transitions;

/// <summary>
/// Reads the record of the rule from the person's registry (E25c). The place is not documented: the name carries a
/// collection id, so the key is found by its ending.
/// </summary>
public sealed class WindowsGameDoNotDisturbSource : IGameDoNotDisturbSource
{
    private const string Root = @"Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current";
    private const string CollectionSuffix = "$windows.data.donotdisturb.quietmoment$quietmomentlist";
    private const string RuleKey = "windows.data.donotdisturb.quietmoment$quietmomentgame";

    public byte[]? ReadRecord()
    {
        try
        {
            using RegistryKey? root = Registry.CurrentUser.OpenSubKey(Root);
            if (root is null)
            {
                return null;
            }

            foreach (string name in root.GetSubKeyNames())
            {
                if (!name.EndsWith(CollectionSuffix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                using RegistryKey? rule = root.OpenSubKey($@"{name}\{RuleKey}");
                if (rule?.GetValue("Data") is byte[] record)
                {
                    return record;
                }
            }

            return null;
        }
        catch (Exception exception) when (exception is IOException or SecurityException or UnauthorizedAccessException)
        {
            return null; // The report says "unknown"; the session goes on.
        }
    }
}
