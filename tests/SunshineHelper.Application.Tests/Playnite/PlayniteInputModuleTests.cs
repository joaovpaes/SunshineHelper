using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Playnite;

public class PlayniteInputModuleTests
{
    private const nint Window = 0x42;

    private readonly FakeSignal _game = new();
    private readonly FakeActivation _activation = new();
    private readonly FakeFinder _finder = new();
    private readonly TimerClock _time = new(DateTimeOffset.UnixEpoch);
    private readonly ListLog _log = new();
    private string? _front = "Playnite.FullscreenApp";
    private Exception? _frontError;

    [Fact]
    public async Task Jogo_fechado_com_o_Playnite_na_frente_avisa_duas_vezes()
    {
        _game.IsOpen = true;
        await Start();

        _game.Set(false);
        _time.Advance(TimeSpan.FromSeconds(1.9));
        _activation.Windows.ShouldBeEmpty();
        _time.Advance(TimeSpan.FromSeconds(0.2));
        _activation.Windows.ShouldBe([Window]);
        _time.Advance(TimeSpan.FromSeconds(10));

        _activation.Windows.ShouldBe([Window, Window]);
    }

    [Fact]
    public async Task Jogo_que_nao_vem_para_a_frente_avisa_o_Playnite()
    {
        await Start();

        _game.Set(true);
        _time.Advance(TimeSpan.FromSeconds(4));
        _activation.Windows.ShouldBeEmpty();
        _time.Advance(TimeSpan.FromSeconds(12));

        _activation.Windows.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData("SomeGame")]
    [InlineData(null)]
    public async Task Sem_o_Playnite_na_frente_nada_e_enviado(string? front)
    {
        await Start();
        _front = front;

        _game.Set(true);
        _time.Advance(TimeSpan.FromSeconds(30));

        _activation.Windows.ShouldBeEmpty();
    }

    [Fact]
    public async Task Evento_repetido_do_mesmo_estado_nao_adia_o_aviso()
    {
        await Start();

        _game.Set(true);
        _time.Advance(TimeSpan.FromSeconds(4));
        _game.Set(true); // The file is created and then written: two events.
        _time.Advance(TimeSpan.FromSeconds(2));

        _activation.Windows.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Fim_da_sessao_cancela_o_que_faltava()
    {
        var module = NewModule();
        await module.ApplyAsync(new DesiredEnvironment(), Token);
        _game.Set(true);

        var reverted = await module.RevertAsync(new ModuleSnapshot { PayloadVersion = 1 }, Token);
        _time.Advance(TimeSpan.FromSeconds(30));

        reverted.Reverted.ShouldBeTrue();
        _game.Watching.ShouldBeFalse();
        _activation.Windows.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("SomeGame")]
    [InlineData("SunshineHelper")] // The overlay, and a moment after it closes.
    [InlineData(null)]
    public async Task Playnite_que_acorda_atras_de_outro_programa_volta_a_ignorar_o_controle(string? front)
    {
        await StartWithGameInFront();
        _front = front;
        _time.Advance(TimeSpan.FromSeconds(50));

        _activation.Awake = true; // Its own progress window, when the library update ends (D-JOGO-ABRE-SOZINHO).
        _time.Advance(TimeSpan.FromMilliseconds(250));

        _activation.Awake.ShouldBeFalse();
        _activation.Windows.ShouldBeEmpty();
    }

    [Fact]
    public async Task Transmissao_retomada_com_o_jogo_aberto_tambem_protege()
    {
        _game.IsOpen = true;
        _front = "SomeGame";
        _activation.Awake = true;

        await Start();
        _time.Advance(TimeSpan.FromMilliseconds(250));

        _activation.Awake.ShouldBeFalse();
    }

    [Fact]
    public async Task Playnite_na_frente_com_jogo_aberto_nao_e_calado()
    {
        await Start();

        _game.Set(true);
        _time.Advance(TimeSpan.FromSeconds(30));

        _activation.Quieted.ShouldBeEmpty();
    }

    [Fact]
    public async Task Playnite_que_volta_para_a_frente_aceita_o_controle_de_novo()
    {
        await StartWithGameInFront();
        _time.Advance(TimeSpan.FromSeconds(20)); // Past the two checks that follow a game's opening.
        _activation.Awake.ShouldBeFalse();

        _front = "Playnite.FullscreenApp";
        _time.Advance(TimeSpan.FromSeconds(3));

        _activation.Awake.ShouldBeTrue();
        _activation.Windows.ShouldBe([Window]); // Once, not at every turn.
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Jogo_fechado_ou_transmissao_encerrada_para_os_avisos(bool endOfStream)
    {
        var module = NewModule();
        await module.ApplyAsync(new DesiredEnvironment(), Token);
        _front = "SomeGame";
        _game.Set(true);
        _time.Advance(TimeSpan.FromSeconds(1));
        int sent = _activation.Quieted.Count;
        sent.ShouldBeGreaterThan(0);

        if (endOfStream)
        {
            await module.RevertAsync(new ModuleSnapshot { PayloadVersion = 1 }, Token);
        }
        else
        {
            _game.Set(false);
        }

        _time.Advance(TimeSpan.FromSeconds(30));

        _activation.Quieted.Count.ShouldBe(sent);
    }

    [Fact]
    public async Task Playnite_fechado_e_procurado_de_novo_sem_pressa()
    {
        _finder.Found = 0;

        await StartWithGameInFront();
        _time.Advance(TimeSpan.FromSeconds(10));

        _finder.Calls.ShouldBeInRange(4, 6); // Every 2 s: it reads the process list (P13).
        _activation.Quieted.ShouldBeEmpty();
    }

    [Fact]
    public async Task Janela_do_Playnite_que_fechou_e_trocada_na_hora()
    {
        const nint Progress = 0x99;
        _finder.Found = Progress;
        await StartWithGameInFront();
        _time.Advance(TimeSpan.FromSeconds(1));

        _finder.Found = Window;
        _activation.Closed = Progress;
        _time.Advance(TimeSpan.FromMilliseconds(250));

        _activation.Quieted[^1].ShouldBe(Window);
    }

    [Fact]
    public async Task O_log_diz_uma_vez_que_calou_e_uma_vez_que_devolveu()
    {
        await StartWithGameInFront();
        _time.Advance(TimeSpan.FromSeconds(20));
        _front = "Playnite.FullscreenApp";
        _time.Advance(TimeSpan.FromSeconds(20));

        _log.Messages.Count(m => m == "behind 'SomeGame': told Playnite it is not active, and again while it stays there").ShouldBe(1);
        _log.Messages.Count(m => m == "back in front: told Playnite it is active").ShouldBe(1);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<ApplyOutcome> Start() => NewModule().ApplyAsync(new DesiredEnvironment(), Token);

    private async Task StartWithGameInFront()
    {
        await Start();
        _front = "SomeGame";
        _game.Set(true);
    }

    // D-LACO-PARA-NO-ERRO: a timer and the file watcher run these on threads of their own, where an error ends the app.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Um_erro_ao_olhar_o_Playnite_nao_derruba_o_app_nem_para_a_vigia(bool whenTelling)
    {
        await StartWithGameInFront();
        var error = new InvalidOperationException("broken");
        _activation.PlaceError = whenTelling ? null : error;
        _activation.TellError = whenTelling ? error : null;
        _time.Advance(TimeSpan.FromMinutes(1));
        _activation.PlaceError = _activation.TellError = null;
        _activation.Awake = true;

        _time.Advance(TimeSpan.FromSeconds(2));

        _activation.Awake.ShouldBeFalse();
        _log.Messages.ShouldContain(message => message.Contains("[9010]", StringComparison.Ordinal) && message.Contains("broken", StringComparison.Ordinal));
        _log.Messages.Count(message => message.Contains("broken", StringComparison.Ordinal)).ShouldBeLessThanOrEqualTo(31, "at the slow pace, not four lines a second");
    }

    [Fact]
    public async Task Um_erro_ao_avisar_o_Playnite_nao_derruba_o_app()
    {
        _game.IsOpen = true;
        await Start();
        _frontError = new InvalidOperationException("broken");

        _game.Set(false);
        _time.Advance(TimeSpan.FromSeconds(3));
        _activation.Windows.ShouldBeEmpty();
        _frontError = null;
        _time.Advance(TimeSpan.FromSeconds(3));

        _activation.Windows.ShouldBe([Window]); // The second of the two notices.
        _log.Messages.ShouldContain(message => message.Contains("broken", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Um_erro_ao_ler_o_jogo_do_Playnite_nao_derruba_o_app()
    {
        await Start();
        _front = "SomeGame";
        _game.Error = new InvalidOperationException("broken");
        _game.Set(true);
        _game.Error = null;
        _activation.Awake = true;

        _game.Set(true); // The file is created and then written: two events.
        _time.Advance(TimeSpan.FromSeconds(1));

        _activation.Awake.ShouldBeFalse();
        _log.Messages.ShouldContain(message => message.Contains("broken", StringComparison.Ordinal));
    }

    private PlayniteInputModule NewModule()
    {
        _activation.InFront = () => _front == "Playnite.FullscreenApp";
        return new(
            _game,
            _finder,
            () => _frontError is not null ? throw _frontError
                : _front is null
                ? ForegroundWindow.Nothing
                : new ForegroundWindow(ForegroundStatus.Found, new ProcessIdentity(7, _front, DateTimeOffset.UnixEpoch), Window),
            _activation,
            new FakeCurrentSettingsProvider(AppSettings.CreateDefault()),
            _time,
            _log);
    }

    private sealed class FakeActivation : IPlayniteActivation
    {
        /// <summary>The windows told that they are active.</summary>
        public List<nint> Windows { get; } = [];

        /// <summary>The windows told that they are not.</summary>
        public List<nint> Quieted { get; } = [];

        /// <summary>What Playnite takes itself for: the last thing it was told, or what a window of its own did.</summary>
        public bool Awake { get; set; }

        public Func<bool> InFront { get; set; } = () => true;

        public nint Closed { get; set; }

        public Exception? PlaceError { get; set; }

        public Exception? TellError { get; set; }

        public PlaynitePlace Place(nint window) =>
            PlaceError is not null ? throw PlaceError
            : window == Closed ? PlaynitePlace.Gone
            : InFront() ? PlaynitePlace.InFront
            : PlaynitePlace.Behind;

        public bool Activate(nint window)
        {
            Windows.Add(window);
            Awake = true;
            return true;
        }

        public bool Deactivate(nint window)
        {
            if (TellError is not null)
            {
                throw TellError;
            }

            Quieted.Add(window);
            Awake = false;
            return true;
        }
    }

    private sealed class FakeFinder : IPlayniteWindowFinder
    {
        public nint Found { get; set; } = Window;

        public int Calls { get; private set; }

        public nint MainWindow(IReadOnlyList<string> processNames)
        {
            Calls++;
            return Found;
        }
    }

    private sealed class ListLog : IDiagnosticLog
    {
        public List<string> Messages { get; } = [];

        public void Write(DiagnosticLevel level, string area, string message) => Messages.Add(message);
    }

    private sealed class FakeSignal : IPlayniteGameReader
    {
        private Action? _changed;

        public bool IsOpen { get; set; }

        public bool Watching => _changed is not null;

        public Exception? Error { get; set; }

        public bool GameIsOpen() => Error is null ? IsOpen : throw Error;

        /// <summary>The controller never asks which game: only whether one is open.</summary>
        public PlayniteGameRecord? GameThatMayBeOpen() => throw new NotSupportedException();

        public IDisposable Watch(Action changed)
        {
            _changed = changed;
            return new Stop(this);
        }

        public void Set(bool open)
        {
            IsOpen = open;
            _changed?.Invoke();
        }

        private sealed class Stop(FakeSignal owner) : IDisposable
        {
            public void Dispose() => owner._changed = null;
        }
    }
}
