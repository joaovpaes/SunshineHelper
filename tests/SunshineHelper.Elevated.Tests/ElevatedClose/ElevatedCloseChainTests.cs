using System.Diagnostics;
using System.Globalization;
using System.Security.Principal;
using Shouldly;
using SunshineHelper.Elevated.ElevatedClose;
using Xunit;

namespace SunshineHelper.Elevated.Tests.ElevatedClose;

/// <summary>
/// The whole <c>elevated-close</c> mode against real processes, with the chain Sunshine builds:
/// a copy of <c>cmd.exe</c> named <c>sunshine.exe</c> (the "Sunshine") starts a copy of
/// <c>powershell.exe</c> named <c>fakegame.exe</c> that shows one window (the "game"). It only runs
/// where the test process is elevated (the CI runner; a developer PC usually is not), because the
/// rules refuse everything that is not. TA3 of the test review (docs/plano/revisao-testes-2026-12-07.md).
/// </summary>
public sealed class ElevatedCloseChainTests : IDisposable
{
    private readonly WindowsElevatedProcessSystem _system = new();
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sh-ta3-" + Guid.NewGuid().ToString("N"));
    private readonly List<Process> _started = [];

    public ElevatedCloseChainTests()
    {
        _ = Directory.CreateDirectory(_folder);
    }

    [Fact]
    public void Fechar_pede_para_a_janela_do_jogo_fechar()
    {
        Process game = StartChain();

        Run("close", game).ShouldBe(ElevatedCloseExitCode.Done);

        game.WaitForExit(10_000).ShouldBeTrue();
    }

    [Fact]
    public void Kill_encerra_o_jogo()
    {
        Process game = StartChain();

        Run("kill", game).ShouldBe(ElevatedCloseExitCode.Done);

        game.WaitForExit(10_000).ShouldBeTrue();
    }

    [Fact]
    public void Suspend_e_Resume_congelam_e_soltam_o_jogo_pelo_modo_inteiro()
    {
        Process game = StartChain();

        Run("suspend", game).ShouldBe(ElevatedCloseExitCode.Done);
        Eventually(() => ThreadsSuspended(game)).ShouldBeTrue();

        Run("resume", game).ShouldBe(ElevatedCloseExitCode.Done);
        Eventually(() => !ThreadsSuspended(game)).ShouldBeTrue();
        game.HasExited.ShouldBeFalse();
    }

    [Fact]
    public void Outro_horario_de_inicio_nao_encerra_nada()
    {
        Process game = StartChain();

        ElevatedCloseExitCode code = (ElevatedCloseExitCode)ElevatedCloseMode.Run(
            ["elevated-close", "kill", game.Id.ToString(CultureInfo.InvariantCulture), (StartTimeOf(game) + 1).ToString(CultureInfo.InvariantCulture)]);

        code.ShouldBe(ElevatedCloseExitCode.NotFound);
        game.HasExited.ShouldBeFalse();
    }

    [Fact]
    public void Jogo_que_nao_veio_do_Sunshine_e_recusado()
    {
        Assert.SkipUnless(IsElevated(), "Needs an elevated test process (the CI runner).");
        Process orphan = StartGame(parentExe: null);

        Run("kill", orphan).ShouldBe(ElevatedCloseExitCode.NotStartedBySunshine);

        orphan.HasExited.ShouldBeFalse();
    }

    [Fact]
    public void Nome_proibido_e_recusado_mesmo_vindo_do_Sunshine()
    {
        Assert.SkipUnless(IsElevated(), "Needs an elevated test process (the CI runner).");
        // The "sunshine" itself is a forbidden name, and it is elevated and has a window? No window:
        // the name rule comes first, so the answer is the name, not the window.
        Process sunshine = StartSunshine();

        Run("kill", sunshine).ShouldBe(ElevatedCloseExitCode.ForbiddenName);

        sunshine.HasExited.ShouldBeFalse();
    }

    public void Dispose()
    {
        foreach (Process process in _started)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    _ = process.WaitForExit(5_000);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // Already gone.
            }

            process.Dispose();
        }

        // A killed process can hold its file for a moment more; try a few times, then leave the
        // temp folder to the runner.
        for (int attempt = 0; attempt < 20; attempt++)
        {
            try
            {
                Directory.Delete(_folder, recursive: true);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(250);
            }
        }
    }

    private static bool IsElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static long StartTimeOf(Process process) => process.StartTime.ToUniversalTime().ToFileTimeUtc();

    private static bool Eventually(Func<bool> condition)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.ElapsedMilliseconds > 30_000)
            {
                return false;
            }

            Thread.Sleep(50);
        }

        return true;
    }

    private static bool ThreadsSuspended(Process process)
    {
        process.Refresh();
        foreach (ProcessThread thread in process.Threads)
        {
            if (thread.ThreadState != System.Diagnostics.ThreadState.Wait || thread.WaitReason != ThreadWaitReason.Suspended)
            {
                return false;
            }
        }

        return process.Threads.Count > 0;
    }

    private static ElevatedCloseExitCode Run(string verb, Process target) =>
        (ElevatedCloseExitCode)ElevatedCloseMode.Run(
            ["elevated-close", verb, target.Id.ToString(CultureInfo.InvariantCulture), StartTimeOf(target).ToString(CultureInfo.InvariantCulture)]);

    /// <summary>Starts sunshine.exe → fakegame.exe (a window) and returns the game.</summary>
    private Process StartChain()
    {
        Assert.SkipUnless(IsElevated(), "Needs an elevated test process (the CI runner).");
        string sunshine = Copy("cmd.exe", "sunshine.exe");
        string game = Copy("WindowsPowerShell\\v1.0\\powershell.exe", "fakegame.exe");
        return StartGame(parentExe: sunshine, gameExe: game);
    }

    private Process StartSunshine()
    {
        string sunshine = Copy("cmd.exe", "sunshine.exe");
        return Track(Process.Start(new ProcessStartInfo(sunshine, "/c ping -n 120 127.0.0.1 >nul")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
        }) ?? throw new InvalidOperationException("sunshine did not start"));
    }

    private Process StartGame(string? parentExe, string? gameExe = null)
    {
        string game = gameExe ?? Copy("WindowsPowerShell\\v1.0\\powershell.exe", "fakegame.exe");
        const string Form = "Add-Type -AssemblyName System.Windows.Forms; $f = New-Object System.Windows.Forms.Form; $f.Text = 'sh-ta3'; [void]$f.ShowDialog()";
        if (parentExe is null)
        {
            return Track(Start(game, "-NoProfile -Command \"" + Form + "\""));
        }

        // cmd runs the game as its child and waits for it.
        _ = Track(Start(parentExe, "/c \"\"" + game + "\" -NoProfile -Command \"" + Form + "\"\""));
        Process child = null!;
        Eventually(() =>
        {
            child = Process.GetProcessesByName("fakegame").FirstOrDefault(p => _system.Describe(p.Id)?.ParentProcessId is { } parent && IsOurs(parent))!;
            return child is not null;
        }).ShouldBeTrue("the fake game did not start under the fake Sunshine");
        _started.Add(child);

        // Give the window a moment to exist before the rules look for it.
        Eventually(() =>
        {
            child.Refresh();
            return child.MainWindowHandle != IntPtr.Zero;
        }).ShouldBeTrue("the fake game never showed its window");
        return child;
    }

    private bool IsOurs(int parentId) => _started.Any(p => p.Id == parentId);

    private static Process Start(string file, string arguments) =>
        Process.Start(new ProcessStartInfo(file, arguments) { UseShellExecute = false, CreateNoWindow = false })
        ?? throw new InvalidOperationException(file + " did not start");

    private Process Track(Process process)
    {
        _started.Add(process);
        return process;
    }

    private string Copy(string systemRelativePath, string newName)
    {
        string source = Path.Combine(Environment.SystemDirectory, systemRelativePath);
        string target = Path.Combine(_folder, newName);
        if (!File.Exists(target))
        {
            File.Copy(source, target);
        }

        return target;
    }
}
