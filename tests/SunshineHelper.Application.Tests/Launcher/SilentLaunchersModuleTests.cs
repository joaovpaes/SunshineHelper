using Shouldly;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;
using SunshineHelper.Protocol;
using Xunit;

namespace SunshineHelper.Application.Tests.Launcher;

/// <summary>E24b: the app opens Steam silently for the session and asks only the one it opened to quit, later.</summary>
public sealed class SilentLaunchersModuleTests : IDisposable
{
    private static readonly DateTimeOffset _start = new(2026, 12, 12, 20, 0, 0, TimeSpan.Zero);

    private readonly TimerClock _time = new(_start);
    private readonly ListDiagnosticLog _log = new();
    private readonly FakeProcessController _processes = new();
    private readonly FakeSessionSnapshotStore _file = new();
    private readonly FakeFlags _flags = new();
    private readonly FakePrograms _programs;
    private bool _sessionActive;
    private AppSettings _settings = new() { SchemaVersion = SettingsSchema.CurrentVersion };
    private SilentLaunchersModule? _module;

    public SilentLaunchersModuleTests() => _programs = new FakePrograms(_processes, _time);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private SilentLaunchersModule Module => _module ??= NewModule();

    private SilentLaunchersModule NewModule() => new(
        _programs,
        _processes,
        _file,
        new FakeCurrentSettingsProvider(_settings),
        _flags,
        () => _sessionActive,
        _log,
        _time);

    public void Dispose() => _module?.Dispose();

    private async Task<ApplyStatus> ApplyAsync() => (await Module.ApplyAsync(new DesiredEnvironment(), Token)).Status;

    private async Task RevertAsync()
    {
        ModuleSnapshot snapshot = await Module.CaptureAsync(Token);
        (await Module.RevertAsync(snapshot, Token)).Reverted.ShouldBeTrue();
    }

    private async Task AfterAsync(TimeSpan time)
    {
        _time.Now += time;
        await Module.CloseDueAsync(Token);
    }

    [Fact]
    public async Task Interruptor_desligado_nao_abre_nada()
    {
        _flags.On = false;

        (await ApplyAsync()).ShouldBe(ApplyStatus.NothingToDo);

        _programs.Started.ShouldBeEmpty();
    }

    [Fact]
    public async Task Abre_so_o_Steam_por_padrao_em_silencio()
    {
        (await ApplyAsync()).ShouldBe(ApplyStatus.Changed);

        _programs.Started.ShouldBe(["steam.exe -silent"]);
    }

    [Fact]
    public async Task Steam_que_a_pessoa_ja_tinha_aberto_nunca_e_tocado()
    {
        _processes.Start(50, "steam", _start.AddHours(-1));

        (await ApplyAsync()).ShouldBe(ApplyStatus.NothingToDo);
        await RevertAsync();
        await AfterAsync(TimeSpan.FromMinutes(10));

        _programs.Started.ShouldBeEmpty();
    }

    [Fact]
    public async Task Pede_a_saida_graciosa_so_5_minutos_depois_do_fim()
    {
        await ApplyAsync();
        await RevertAsync();

        await AfterAsync(TimeSpan.FromMinutes(4));
        _programs.Started.Count.ShouldBe(1);

        await AfterAsync(TimeSpan.FromMinutes(1));
        _programs.Started.ShouldBe(["steam.exe -silent", "steam.exe -shutdown"]);
        _file.Exists().ShouldBeFalse();
        _processes.Calls.ShouldNotContain(call => call.StartsWith("kill:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Sair_do_Jogo_depois_de_desconectar_ainda_fecha_o_launcher()
    {
        var profile = TestProfiles.FollowClient();
        _settings = _settings with { DefaultProfileId = profile.Id, Profiles = [profile] };
        var session = new FakeSessionSnapshotStore();
        var orchestrator = new SessionOrchestrator([Module], session, new FakeBootIdentityProvider(), _time);
        using var handler = new TriggerChannelHandler(
            orchestrator, new FakeCurrentSettingsProvider(_settings), silentLaunchers: Module);

        await handler.HandleAsync(new TriggerRequest { Op = TriggerOp.SessionStart, Client = new ClientInfo { Name = "Tablet" } }, Token);
        await handler.HandleAsync(new TriggerRequest { Op = TriggerOp.SessionEnd, Reason = SessionEndReason.Disconnect }, Token);
        await AfterAsync(TimeSpan.FromMinutes(10));
        _programs.Started.Count.ShouldBe(1); // Disconnected only: the game may still be there for a /resume.

        await handler.HandleAsync(new TriggerRequest { Op = TriggerOp.SessionEnd }, Token);
        await AfterAsync(TimeSpan.FromMinutes(5));

        _programs.Started[^1].ShouldBe("steam.exe -shutdown");
    }

    [Fact]
    public async Task Sessao_nova_antes_do_prazo_assume_o_launcher()
    {
        await ApplyAsync();
        await RevertAsync();
        _time.Now += TimeSpan.FromMinutes(2);

        (await ApplyAsync()).ShouldBe(ApplyStatus.Changed);
        _sessionActive = true;
        await AfterAsync(TimeSpan.FromMinutes(10));
        _programs.Started.Count.ShouldBe(1);

        _sessionActive = false;
        await RevertAsync();
        await AfterAsync(TimeSpan.FromMinutes(5));
        _programs.Started[^1].ShouldBe("steam.exe -shutdown");
    }

    [Fact]
    public async Task Com_jogo_da_Steam_rodando_o_fechamento_espera()
    {
        await ApplyAsync();
        await RevertAsync();
        _programs.GameRunning = true;

        await AfterAsync(TimeSpan.FromMinutes(5));
        _programs.Started.Count.ShouldBe(1);

        _programs.GameRunning = false;
        await AfterAsync(TimeSpan.FromMinutes(5));
        _programs.Started[^1].ShouldBe("steam.exe -shutdown");
    }

    [Fact]
    public async Task Steam_fechado_e_reaberto_pela_pessoa_nao_e_tocado()
    {
        await ApplyAsync();
        await RevertAsync();
        _processes.Running.Clear();
        _processes.Start(999, "steam", _start.AddMinutes(1));

        await AfterAsync(TimeSpan.FromMinutes(5));

        _programs.Started.Count.ShouldBe(1);
        _file.Exists().ShouldBeFalse();
    }

    [Fact]
    public async Task Sem_saida_graciosa_o_launcher_fica_aberto()
    {
        _settings = new AppSettings { SchemaVersion = SettingsSchema.CurrentVersion, Launcher = new LauncherSettings { SilentOpen = new Dictionary<string, bool> { ["ea"] = true, ["steam"] = false } } };
        await ApplyAsync();
        _programs.Started.ShouldBe(["EADesktop.exe --silent"]);

        await RevertAsync();

        _file.Exists().ShouldBeFalse();
    }

    [Fact]
    public async Task Pendencia_gravada_e_cumprida_por_um_app_que_reiniciou()
    {
        await ApplyAsync();
        await RevertAsync();
        _time.Now += TimeSpan.FromMinutes(30);

        using SilentLaunchersModule restarted = NewModule();
        await restarted.CloseDueAsync(Token);

        _programs.Started[^1].ShouldBe("steam.exe -shutdown");
    }

    [Fact]
    public async Task Lista_estragada_e_ignorada()
    {
        _file.Content = "{ não é json";

        await Module.CloseDueAsync(Token);

        _programs.Started.ShouldBeEmpty();
    }

    // D-LACO-PARA-NO-ERRO: the loop used to end for good, and what the app opened stayed open until the app started again.
    [Fact]
    public async Task Um_erro_inesperado_nao_para_o_fechamento_dos_launchers()
    {
        await ApplyAsync();
        await RevertAsync();
        _processes.FindError = new InvalidOperationException("broken");
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(Token);
        Task running = Module.RunAsync(stopping.Token);
        _time.Advance(TimeSpan.FromMinutes(6));
        _programs.Started.Count.ShouldBe(1);

        _processes.FindError = null;
        _time.Advance(TimeSpan.FromMinutes(1));

        _programs.Started[^1].ShouldBe("steam.exe -shutdown");
        _log.Contains(DiagnosticLevel.Error, "broken").ShouldBeTrue();
        await stopping.CancelAsync();
        await running;
    }

    [Fact]
    public async Task Fechar_o_app_logo_depois_de_um_arquivo_preso_termina_sem_erro()
    {
        await ApplyAsync();
        _file.ThrowOnRead = new IOException("busy");
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(Token);
        Task running = Module.RunAsync(stopping.Token);
        _log.Contains(DiagnosticLevel.Warning, "busy").ShouldBeTrue();

        await stopping.CancelAsync();

        await running; // As the app does when it closes: an error here would skip the rest of the closing.
    }

    private sealed class FakePrograms(FakeProcessController processes, FakeTimeProvider time) : ILauncherPrograms
    {
        private int _nextId = 100;

        public List<string> Started { get; } = [];

        public bool GameRunning { get; set; }

        public string? PathOf(CurtainLauncher launcher) => launcher switch
        {
            CurtainLauncher.Steam => "steam.exe",
            CurtainLauncher.Ea => "EADesktop.exe",
            _ => null,
        };

        public ProcessIdentity? Start(string path, string arguments)
        {
            Started.Add($"{path} {arguments}");
            return processes.Start(_nextId++, Path.GetFileNameWithoutExtension(path), time.GetUtcNow());
        }

        public bool IsGameRunning(CurtainLauncher launcher) => GameRunning;

        public bool Owns(CurtainLauncher launcher, int processId) => false;
    }

    private sealed class FakeFlags : IFeatureFlags
    {
        public bool On { get; set; } = true;

        public bool IsEnabled(string key) => On;
    }
}
