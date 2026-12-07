using Shouldly;
using SunshineHelper.Application.Controller;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Gamepad;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Controller;

/// <summary>The watcher uses the combos of the profile in use and can be suspended while a combo
/// is recorded (docs/adr/0020-combos-por-perfil-e-gravacao-pelo-overlay.md).</summary>
public class ControllerWatcherProfileTests
{
    private const GamepadButtons SelectY = GamepadButtons.Back | GamepadButtons.Y;
    private const GamepadButtons ShouldersY = GamepadButtons.LeftShoulder | GamepadButtons.RightShoulder | GamepadButtons.Y;

    private readonly ManualTimeProvider _time = new();
    private readonly ScriptedGamepadReader _reader = new();
    private readonly FakeSessionSnapshotStore _store = new() { Content = "{}" };
    private readonly ListDiagnosticLog _log = new();
    private readonly FakeCurrentSettingsProvider _settings = new(Settings(overlay: false));
    private readonly FakeActiveProfileSource _profiles = new();
    private readonly List<string> _events = [];
    private readonly ControllerWatcher _watcher;

    public ControllerWatcherProfileTests()
    {
        _watcher = new ControllerWatcher(_reader, _store, _settings, _time, _log, _profiles);
        _watcher.ComboFired += (combo, index) => _events.Add($"fired:{combo.Id}");
        _watcher.ComboHoldCancelled += (combo, index) => _events.Add($"cancelled:{combo.Id}");
    }

    private static ClientProfile Profile(string id, ComboSettings? closeGame = null) => new()
    {
        Id = id,
        Name = id,
        Display = new DisplayProfileSettings
        {
            Resolution = new ProfileValue<Resolution> { Mode = ProfileValueMode.FollowClient },
            Hdr = new ProfileValue<bool> { Mode = ProfileValueMode.FollowClient },
            FpsLimit = new ProfileValue<int> { Mode = ProfileValueMode.FollowClient },
        },
        Controller = closeGame is null ? null : new ProfileControllerSettings { CloseGameCombo = closeGame },
    };

    private static AppSettings Settings(bool overlay) =>
        AppSettings.CreateDefault() with
        {
            Controller = new ControllerSettings
            {
                CloseGame = new CloseGameSettings { Enabled = true },
                Overlay = new OverlaySettings { Enabled = overlay },
            },
            Profiles =
            [
                Profile("celular", new ComboSettings
                {
                    Buttons = [GamepadButtons.LeftShoulder, GamepadButtons.RightShoulder, GamepadButtons.Y],
                    HoldMs = 5_000,
                }),
                Profile("tv"),
            ],
        };

    private void Run(int milliseconds)
    {
        for (int elapsed = 0; elapsed < milliseconds; elapsed += 16)
        {
            _watcher.Step();
            _time.AdvanceMilliseconds(16);
        }
    }

    private string Events() => string.Join(' ', _events);

    [Fact]
    public void Perfil_com_combo_proprio_troca_o_combo_de_fechar_o_jogo()
    {
        _profiles.ProfileId = "celular";
        _reader.Connect(0, SelectY);

        Run(6000);
        _events.ShouldBeEmpty();

        _reader.Connect(0, GamepadButtons.None);
        Run(100);
        _reader.Connect(0, ShouldersY);
        Run(5500);

        Events().ShouldBe("fired:closeGame");
    }

    [Fact]
    public void Perfil_sem_combo_proprio_usa_o_global()
    {
        _profiles.ProfileId = "tv";
        _reader.Connect(0, SelectY);

        Run(5500);

        Events().ShouldBe("fired:closeGame");
    }

    [Fact]
    public void Perfil_que_nao_existe_mais_usa_o_global()
    {
        _profiles.ProfileId = "apagado";
        _reader.Connect(0, SelectY);

        Run(5500);

        Events().ShouldBe("fired:closeGame");
    }

    [Fact]
    public void Sem_fonte_do_perfil_usa_o_global()
    {
        var watcher = new ControllerWatcher(_reader, _store, _settings, _time, _log);
        var fired = 0;
        watcher.ComboFired += (combo, index) => fired++;
        _reader.Connect(0, SelectY);

        for (int elapsed = 0; elapsed < 5500; elapsed += 16)
        {
            watcher.Step();
            _time.AdvanceMilliseconds(16);
        }

        fired.ShouldBe(1);
    }

    [Fact]
    public void Trocar_de_perfil_no_meio_cancela_a_segurada_e_adota_o_combo_novo()
    {
        _profiles.ProfileId = "celular";
        _reader.Connect(0, ShouldersY);
        Run(3000);

        _profiles.ProfileId = "tv";
        Run(3000);

        Events().ShouldBe("cancelled:closeGame");

        _reader.Connect(0, GamepadButtons.None);
        Run(100);
        _reader.Connect(0, SelectY);
        Run(5500);

        Events().ShouldBe("cancelled:closeGame fired:closeGame");
    }

    [Fact]
    public void Le_o_perfil_so_uma_vez_por_segundo()
    {
        _profiles.ProfileId = "tv";

        Run(3000);

        _profiles.Reads.ShouldBeInRange(3, 4);
    }

    [Fact]
    public void Sem_sessao_nao_pergunta_o_perfil()
    {
        _store.Content = null;

        Run(3000);

        _profiles.Reads.ShouldBe(0);
    }

    [Fact]
    public void Leitura_do_perfil_lenta_nao_trava_o_laco_e_vale_quando_termina()
    {
        var slow = new TaskCompletionSource<string?>();
        _profiles.Pending = slow.Task;
        _reader.Connect(0, ShouldersY);

        Run(3000);
        _events.ShouldBeEmpty();
        _profiles.Reads.ShouldBe(1);

        slow.SetResult("celular");
        Run(5500);

        Events().ShouldBe("fired:closeGame");
    }

    [Fact]
    public void Leitura_do_perfil_com_erro_usa_o_combo_global_e_registra()
    {
        _profiles.Pending = Task.FromException<string?>(new InvalidOperationException("quebrou"));
        _reader.Connect(0, SelectY);

        Run(5500);

        Events().ShouldBe("fired:closeGame");
        _log.Contains(DiagnosticLevel.Error, "profile read failed: quebrou").ShouldBeTrue();
    }

    [Fact]
    public void O_log_diz_de_onde_vem_cada_combo()
    {
        _settings.Current = Settings(overlay: true);
        _profiles.ProfileId = "celular";

        Run(100);

        _log.Contains(DiagnosticLevel.Info, "watching the controllers for 2 combo(s): closeGame (profile 'celular'), overlay (global)").ShouldBeTrue();
    }

    [Fact]
    public void Suspenso_nenhum_combo_dispara()
    {
        _reader.Connect(0, SelectY);
        using (_watcher.SuspendCombos())
        {
            Run(6000);
        }

        _events.ShouldBeEmpty();
    }

    [Fact]
    public void Suspender_cancela_a_segurada_em_andamento()
    {
        _reader.Connect(0, SelectY);
        Run(3000);

        using (_watcher.SuspendCombos())
        {
            Run(100);
        }

        Events().ShouldBe("cancelled:closeGame");
    }

    [Fact]
    public void Depois_de_suspenso_precisa_soltar_os_botoes_antes_de_contar()
    {
        _reader.Connect(0, SelectY);
        using (_watcher.SuspendCombos())
        {
            Run(1000);
        }

        // Still holding the buttons from the recording: nothing counts.
        Run(6000);
        _events.ShouldBeEmpty();

        _reader.Connect(0, GamepadButtons.None);
        Run(100);
        _reader.Connect(0, SelectY);
        Run(5500);

        Events().ShouldBe("fired:closeGame");
    }

    [Fact]
    public void Suspensoes_sobrepostas_so_acabam_na_ultima()
    {
        var first = _watcher.SuspendCombos();
        var second = _watcher.SuspendCombos();
        first.Dispose();
        first.Dispose();

        _reader.Connect(0, SelectY);
        Run(6000);
        _events.ShouldBeEmpty();

        second.Dispose();
        _reader.Connect(0, GamepadButtons.None);
        Run(100);
        _reader.Connect(0, SelectY);
        Run(5500);

        Events().ShouldBe("fired:closeGame");
    }
}

internal sealed class FakeActiveProfileSource : IActiveProfileSource
{
    public string? ProfileId { get; set; }

    public int Reads { get; private set; }

    public Task<string?>? Pending { get; set; }

    public ValueTask<string?> ReadActiveProfileIdAsync(CancellationToken cancellationToken)
    {
        Reads++;
        return Pending is { } pending ? new ValueTask<string?>(pending) : new ValueTask<string?>(ProfileId);
    }
}
