using Shouldly;
using SunshineHelper.Application.Audio;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using Xunit;

namespace SunshineHelper.Application.Tests.Playnite;

public class PlayniteInputModuleTests
{
    private const nint Window = 0x42;

    private readonly FakeSignal _game = new();
    private readonly FakeActivation _activation = new();
    private readonly FakeFlags _flags = new();
    private readonly TimerClock _time = new();
    private string? _front = "Playnite.FullscreenApp";

    [Fact]
    public async Task Interruptor_desligado_nao_vigia()
    {
        _flags.On = false;

        var applied = await Start();

        applied.Status.ShouldBe(ApplyStatus.NothingToDo);
        _game.Watching.ShouldBeFalse();
    }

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

    [Fact]
    public async Task Desligar_a_chave_durante_a_sessao_para_os_avisos()
    {
        await Start();
        _game.Set(true);
        _flags.On = false;

        _time.Advance(TimeSpan.FromSeconds(30));

        _activation.Windows.ShouldBeEmpty();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<ApplyOutcome> Start() => NewModule().ApplyAsync(new DesiredEnvironment(), Token);

    private PlayniteInputModule NewModule() => new(
        _game,
        () => _front is null
            ? ForegroundWindow.Nothing
            : new ForegroundWindow(ForegroundStatus.Found, new ProcessIdentity(7, _front, DateTimeOffset.UnixEpoch), Window),
        _activation,
        new FakeCurrentSettingsProvider(AppSettings.CreateDefault()),
        _flags,
        _time,
        NullDiagnosticLog.Instance);

    /// <summary>A clock whose one-shot timers fire while it is advanced.</summary>
    private sealed class TimerClock : TimeProvider
    {
        private readonly List<Timer> _timers = [];
        private TimeSpan _now;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new Timer(this, () => callback(state), _now + dueTime);
            _timers.Add(timer);
            return timer;
        }

        public void Advance(TimeSpan by)
        {
            TimeSpan until = _now + by;
            while (_timers.Where(t => t.Due <= until).MinBy(t => t.Due) is { } next)
            {
                _now = next.Due;
                _timers.Remove(next);
                next.Fire();
            }

            _now = until;
        }

        private sealed class Timer(TimerClock owner, Action fire, TimeSpan due) : ITimer
        {
            public TimeSpan Due => due;

            public void Fire() => fire();

            public bool Change(TimeSpan dueTime, TimeSpan period) => false;

            public void Dispose() => owner._timers.Remove(this);

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }

    private sealed class FakeFlags : IFeatureFlags
    {
        public bool On { get; set; } = true;

        public bool IsEnabled(string key) => On && key == FeatureCatalog.ReactivatePlayniteKey;
    }

    private sealed class FakeActivation : IPlayniteActivation
    {
        public List<nint> Windows { get; } = [];

        public bool Activate(nint window)
        {
            Windows.Add(window);
            return true;
        }

        public bool Deactivate(nint window) => throw new InvalidOperationException("This module never tells Playnite it is not active.");
    }

    private sealed class FakeSignal : IPlayniteGameSignal
    {
        private Action? _changed;

        public bool IsOpen { get; set; }

        public bool Watching => _changed is not null;

        public bool GameIsOpen() => IsOpen;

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
