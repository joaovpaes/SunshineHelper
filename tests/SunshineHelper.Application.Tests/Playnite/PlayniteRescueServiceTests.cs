using Shouldly;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Tests.Settings;
using SunshineHelper.Domain.Features;
using Xunit;

namespace SunshineHelper.Application.Tests.Playnite;

/// <summary>E12d: "Restore the PC" in Playnite's menu. The extension drops a request file; the app, if it is running and
/// the switch is on, does the same "Restore now" as the overlay. A request that waited for a closed app is dropped.</summary>
public class PlayniteRescueServiceTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 11, 16, 0, 0, TimeSpan.Zero);

    private readonly FakeRequest _request = new();
    private readonly FakeFlags _flags = new() { On = true };
    private readonly FakeTimeProvider _time = new(_now);
    private readonly List<PlayniteRescueResult> _reported = [];
    private int _restores;
    private bool _restoreOk = true;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PlayniteRescueService NewService() => new(
        _request,
        _flags,
        _time,
        NullDiagnosticLog.Instance,
        _ =>
        {
            _restores++;
            return Task.FromResult(_restoreOk);
        },
        _reported.Add);

    [Fact]
    public async Task Sem_pedido_nao_faz_nada()
    {
        (await NewService().HandleAsync(Token)).ShouldBe(PlayniteRescueResult.None);

        _restores.ShouldBe(0);
        _reported.ShouldBeEmpty();
    }

    [Fact]
    public async Task Pedido_recente_restaura_avisa_e_apaga_o_arquivo()
    {
        _request.Pending = _now.AddSeconds(-5);

        (await NewService().HandleAsync(Token)).ShouldBe(PlayniteRescueResult.Restored);

        _restores.ShouldBe(1);
        _reported.ShouldBe([PlayniteRescueResult.Restored]);
        _request.Pending.ShouldBeNull();
    }

    [Fact]
    public async Task Restauracao_que_falha_avisa_a_falha()
    {
        _request.Pending = _now;
        _restoreOk = false;

        (await NewService().HandleAsync(Token)).ShouldBe(PlayniteRescueResult.Failed);

        _reported.ShouldBe([PlayniteRescueResult.Failed]);
    }

    [Fact]
    public async Task Interruptor_desligado_apaga_o_pedido_e_nao_restaura()
    {
        _flags.On = false;
        _request.Pending = _now;

        (await NewService().HandleAsync(Token)).ShouldBe(PlayniteRescueResult.Ignored);

        _restores.ShouldBe(0);
        _request.Pending.ShouldBeNull();
        _reported.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(-121)]
    [InlineData(-3600)]
    [InlineData(61)]
    public async Task Pedido_velho_ou_do_futuro_e_descartado_sem_restaurar(int secondsFromNow)
    {
        _request.Pending = _now.AddSeconds(secondsFromNow);

        (await NewService().HandleAsync(Token)).ShouldBe(PlayniteRescueResult.Ignored);

        _restores.ShouldBe(0);
        _request.Pending.ShouldBeNull();
        _reported.ShouldBeEmpty();
    }

    [Fact]
    public async Task Limite_de_dois_minutos_ainda_vale()
    {
        _request.Pending = _now.AddSeconds(-120);

        (await NewService().HandleAsync(Token)).ShouldBe(PlayniteRescueResult.Restored);
    }

    private sealed class FakeRequest : IPlayniteRescueRequest
    {
        public DateTimeOffset? Pending { get; set; }

        public DateTimeOffset? Take()
        {
            DateTimeOffset? taken = Pending;
            Pending = null;
            return taken;
        }

        public IDisposable Watch(Action changed) => new Nothing();

        private sealed class Nothing : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }

    private sealed class FakeFlags : IFeatureFlags
    {
        public bool On { get; set; }

        public bool IsEnabled(string key) => On && key == FeatureCatalog.PlayniteRescueMenuKey;
    }
}
