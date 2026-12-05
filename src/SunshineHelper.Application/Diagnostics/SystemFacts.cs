using System.Globalization;
using System.Text.RegularExpressions;
using SunshineHelper.Application.Controller;
using SunshineHelper.Domain.Gamepad;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>One active screen. The HDR values are null when Windows would not say.</summary>
public sealed record MonitorFacts(string Name, bool Primary, int Width, int Height, double RefreshHz, bool? HdrSupported, bool? HdrEnabled);

public sealed record GpuFacts(string Name, string? DriverVersion, string? DriverDate);

public sealed record DriverFacts(bool Installed, string? Version);

/// <summary>A running program. <paramref name="Elevated"/>: the app cannot open it
/// (administrator or system). Never a window title (P11).</summary>
public sealed record ProcessFacts(string Name, int Id, bool Elevated, bool InFront);

/// <summary>The version of a program the app works with; null when it was not found.</summary>
public sealed record ProgramVersion(string Program, string? Version);

/// <summary>What the PC looks like right now. Read-only; each answer is null when it cannot be read.</summary>
public interface ISystemFactsReader
{
    IReadOnlyList<MonitorFacts>? Monitors();

    IReadOnlyList<GpuFacts>? Gpus();

    /// <summary>ViGEmBus, the virtual controller driver Sunshine uses.</summary>
    DriverFacts? VirtualGamepadDriver();

    /// <summary>The running processes with these names, and the one in front whatever its name.</summary>
    IReadOnlyList<ProcessFacts>? Processes(IReadOnlyCollection<string> names);
}

/// <summary>Screens, graphics card, controllers and versions for the Environment section, and
/// the programs that matter for the State section (ADR 0038). All of it is "now", not the window.</summary>
public sealed partial class SystemSource(
    ISystemFactsReader reader, IGamepadReader gamepads, IReadOnlyList<ProgramVersion> versions, int ownProcessId = 0) : IDiagnosticSource
{
    public static readonly IReadOnlyList<string> RelevantProcesses =
        ["sunshine", "sunshinesvc", "Playnite.DesktopApp", "Playnite.FullscreenApp", "RTSS", "RTSSHooksLoader64", "steam", "SunshineHelper"];

    public string Name => "system";

    public Task<DiagnosticSourceResult> CollectAsync(DiagnosticWindow window, CancellationToken cancellationToken)
    {
        List<string> warnings = [];
        List<string> environment = [];

        var monitors = reader.Monitors();
        if (monitors is null)
        {
            warnings.Add("monitors could not be read");
        }
        else
        {
            environment.AddRange(monitors.Select((monitor, index) => Describe(monitor, index + 1)));
        }

        var gpus = reader.Gpus();
        if (gpus is null)
        {
            warnings.Add("GPU could not be read");
        }
        else
        {
            environment.AddRange(gpus.Select(gpu => "GPU: " + gpu.Name + " · driver " + Version(gpu.DriverVersion, "unknown")
                + (gpu.DriverDate is null ? string.Empty : " (" + gpu.DriverDate + ")")));
        }

        var slots = Enumerable.Range(0, ComboDetector.MaxControllers).Where(slot => gamepads.Read(slot).Connected).ToList();
        environment.Add("XInput controllers connected now: " + (slots.Count == 0 ? "none" : "slots " + string.Join(", ", slots)));

        var driver = reader.VirtualGamepadDriver();
        if (driver is null)
        {
            warnings.Add("the ViGEmBus driver could not be read");
        }
        else
        {
            environment.Add("ViGEmBus driver: " + (driver.Installed ? "installed, version " + Version(driver.Version, "unknown") : "not installed"));
        }

        environment.AddRange(versions.Select(version => version.Program + " version: " + Version(version.Version, "not found")));

        var processes = reader.Processes(RelevantProcesses);
        if (processes is null)
        {
            warnings.Add("processes could not be read");
        }

        return Task.FromResult(new DiagnosticSourceResult(Name)
        {
            HasLog = false,
            Environment = environment,
            State = [.. (processes ?? []).Where(process => process.Id != ownProcessId).Select(Describe)],
            Warnings = warnings,
        });
    }

    // Four numbers with dots look like an IP address to the redactor, which would hide the
    // version: the last one is written apart (the redactor stays strict).
    private static string Version(string? version, string whenMissing) =>
        version is null ? whenMissing : FourPartVersion().Replace(version, "$1 (build $2)");

    [GeneratedRegex(@"\b(\d+\.\d+\.\d+)\.(\d+)\b", RegexOptions.CultureInvariant)]
    private static partial Regex FourPartVersion();

    private static string Describe(MonitorFacts monitor, int number)
    {
        string hdr = (monitor.HdrSupported, monitor.HdrEnabled) switch
        {
            (false, _) => "not supported",
            (_, true) => "on",
            (_, false) => "off",
            _ => "unknown",
        };
        return string.Create(
            CultureInfo.InvariantCulture,
            $"monitor {number}{(monitor.Primary ? " (main)" : string.Empty)}: {(monitor.Name.Length == 0 ? "(no name)" : monitor.Name)} · {monitor.Width}x{monitor.Height} at {monitor.RefreshHz:0.##} Hz · HDR {hdr}");
    }

    private static string Describe(ProcessFacts process) => string.Create(
        CultureInfo.InvariantCulture,
        $"process: {process.Name} (PID {process.Id}) · {(process.Elevated ? "administrator or system" : "normal user")}{(process.InFront ? " · in front" : string.Empty)}");
}
