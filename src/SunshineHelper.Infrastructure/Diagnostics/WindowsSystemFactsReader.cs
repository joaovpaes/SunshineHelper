using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Infrastructure.CloseGame;
using SunshineHelper.Infrastructure.Display;
using SunshineHelper.Infrastructure.Launcher;
using SunshineHelper.Infrastructure.Overlay;
using Windows.Win32;
using Windows.Win32.Devices.Display;
using Windows.Win32.Foundation;

namespace SunshineHelper.Infrastructure.Diagnostics;

/// <summary>Reads screens, graphics card, ViGEmBus and processes as a normal user. Changes nothing.</summary>
public sealed class WindowsSystemFactsReader : ISystemFactsReader
{
    private const string DisplayClassKey = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
    private const string ViGEmBusKey = @"SYSTEM\CurrentControlSet\Services\ViGEmBus";

    public unsafe IReadOnlyList<MonitorFacts>? Monitors()
    {
        const QUERY_DISPLAY_CONFIG_FLAGS flags = QUERY_DISPLAY_CONFIG_FLAGS.QDC_ONLY_ACTIVE_PATHS;
        if (PInvoke.GetDisplayConfigBufferSizes(flags, out uint pathCount, out uint modeCount) != WIN32_ERROR.ERROR_SUCCESS)
        {
            return null;
        }

        var paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
        var modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
        fixed (DISPLAYCONFIG_PATH_INFO* pathsPtr = paths)
        fixed (DISPLAYCONFIG_MODE_INFO* modesPtr = modes)
        {
            if (PInvoke.QueryDisplayConfig(flags, ref pathCount, pathsPtr, ref modeCount, modesPtr, null) != WIN32_ERROR.ERROR_SUCCESS)
            {
                return null;
            }
        }

        List<MonitorFacts> found = [];
        foreach (var path in paths.Take((int)pathCount))
        {
            uint index = path.sourceInfo.Anonymous.modeInfoIdx;
            if (index >= modeCount)
            {
                continue;
            }

            var source = modes[index].Anonymous.sourceMode;
            var rate = path.targetInfo.refreshRate;
            var (supported, enabled) = Hdr(path.targetInfo);
            found.Add(new MonitorFacts(
                MonitorName(path.targetInfo),
                source.position.x == 0 && source.position.y == 0,
                (int)source.width,
                (int)source.height,
                rate.Denominator == 0 ? 0 : (double)rate.Numerator / rate.Denominator,
                supported,
                enabled));
        }

        return found;
    }

    public IReadOnlyList<GpuFacts>? Gpus()
    {
        try
        {
            using var adapters = Registry.LocalMachine.OpenSubKey(DisplayClassKey);
            if (adapters is null)
            {
                return null;
            }

            List<GpuFacts> found = [];
            foreach (string name in adapters.GetSubKeyNames().Where(name => name.All(char.IsAsciiDigit)))
            {
                using var adapter = adapters.OpenSubKey(name);
                if (adapter?.GetValue("DriverDesc") is string description)
                {
                    found.Add(new GpuFacts(description, adapter.GetValue("DriverVersion") as string, adapter.GetValue("DriverDate") as string));
                }
            }

            return [.. found.Distinct()];
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }

    public DriverFacts? VirtualGamepadDriver()
    {
        try
        {
            using var service = Registry.LocalMachine.OpenSubKey(ViGEmBusKey);
            if (service is null)
            {
                return new DriverFacts(false, null);
            }

            // ImagePath looks like \SystemRoot\System32\DriverStore\...\ViGEmBus.sys
            string? image = (service.GetValue("ImagePath") as string)?.Replace(
                @"\SystemRoot", Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase);
            return new DriverFacts(true, InstalledVersions.OfFile(image));
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }

    public IReadOnlyList<ProcessFacts>? Processes(IReadOnlyCollection<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        int front = WindowsForegroundFocus.GetForegroundProcessId();
        var running = SystemProcessList.Read();
        if (running.Count == 0)
        {
            return null;
        }

        return [.. running
            .Where(process => process.Id == front || names.Contains(process.Name, StringComparer.OrdinalIgnoreCase))
            .Select(process => new ProcessFacts(process.Name, process.Id, !CanOpen(process.Id), process.Id == front))];
    }

    private static bool CanOpen(int id)
    {
        try
        {
            using var process = Process.GetProcessById(id);
            return WindowsProcessController.TryIdentify(process) is not null;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }

    private static (bool? Supported, bool? Enabled) Hdr(DISPLAYCONFIG_PATH_TARGET_INFO target)
    {
        try
        {
            var (supported, enabled) = HdrModule.QueryAdvancedColorState(new HdrModule.DisplayTarget(target.adapterId, target.id));
            return (supported, enabled);
        }
        catch (InvalidOperationException)
        {
            return (null, null);
        }
    }

    private static string MonitorName(DISPLAYCONFIG_PATH_TARGET_INFO target)
    {
        var request = new DISPLAYCONFIG_TARGET_DEVICE_NAME
        {
            header = new DISPLAYCONFIG_DEVICE_INFO_HEADER
            {
                type = DISPLAYCONFIG_DEVICE_INFO_TYPE.DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME,
                size = (uint)Marshal.SizeOf<DISPLAYCONFIG_TARGET_DEVICE_NAME>(),
                adapterId = target.adapterId,
                id = target.id,
            },
        };
        return PInvoke.DisplayConfigGetDeviceInfo(ref request.header) == 0
            ? request.monitorFriendlyDeviceName.ToString()
            : string.Empty;
    }
}
