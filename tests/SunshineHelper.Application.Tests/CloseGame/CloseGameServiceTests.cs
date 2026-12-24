using Shouldly;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.CloseGame;

/// <summary>A round of the close-game combo from the hold to the end: what it announces, closing at the first request, and the pause
/// after it. Each other subject has a file of its own (<c>CloseGame*Tests.cs</c>).</summary>
public sealed class CloseGameServiceTests : CloseGameServiceTest
{
    [Fact]
    public async Task Avisa_quando_vai_fechar_e_como_terminou()
    {
        List<string> events = [];
        _service.Closing += name => events.Add("closing:" + name);
        _service.Closed += result => events.Add("closed:" + result);
        _env.ClosesPolitely.Add(_game.Id);

        await HoldAsync();

        events.ShouldBe(["closing:Charlie", "closed:Closed"]);
    }

    [Fact]
    public async Task Avisa_que_o_jogo_continuou_aberto()
    {
        List<CloseGameResult> results = [];
        _service.Closed += results.Add;

        await HoldAsync();

        results.ShouldBe([CloseGameResult.AwaitingConfirmation], "asked, and it may still be closing");
    }

    [Fact]
    public async Task Jogo_que_fecha_ao_pedir_fecha_e_volta_ao_launcher()
    {
        _env.ClosesPolitely.Add(_game.Id);

        var outcome = await HoldAsync();

        outcome.Result.ShouldBe(CloseGameResult.Closed);
        outcome.ProcessName.ShouldBe("Charlie");
        _env.Calls.ShouldContain("closeWindow:200:2000");
        _env.Calls.ShouldContain("wait:200:5000");
        _env.Calls.ShouldContain("front:Playnite.FullscreenApp");
        _env.Calls.ShouldNotContain(c => c.StartsWith("kill", StringComparison.Ordinal));
        _env.Running.ShouldContain(_playnite);
    }

    [Fact]
    public async Task Depois_de_fechar_o_jogo_do_launcher_o_launcher_sozinho_nao_e_alvo()
    {
        var emulator = _env.StartWindowedChild(_playnite, 300, "Ryujinx", _sessionStart.AddMinutes(5));
        _env.ClosesPolitely.Add(emulator.Id);
        _env.Focus(_playnite);
        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Closed);

        Advance(CloseGameService.Cooldown + TimeSpan.FromSeconds(1));
        var again = await HoldAsync();

        again.Result.ShouldBe(CloseGameResult.Protected);
        _env.Running.ShouldContain(_playnite);
        _env.Calls.ShouldNotContain("killTree:100");
    }

    [Fact]
    public async Task Pausa_depois_de_fechar_ignora_o_combo_mesmo_com_o_playnite_em_foco()
    {
        _env.ClosesPolitely.Add(_game.Id);
        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Closed);
        _env.Focus(_playnite);
        _env.Calls.Clear();

        Advance(TimeSpan.FromSeconds(4));
        (await HoldAsync()).Result.ShouldBe(CloseGameResult.CoolingDown);
        _env.Calls.ShouldBeEmpty();

        Advance(TimeSpan.FromSeconds(2));
        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Protected);
        _env.Running.ShouldContain(_playnite);
    }

    [Fact]
    public async Task Jogo_que_ja_tinha_fechado_conta_como_fechado()
    {
        _env.Running.Remove(_game);

        (await HoldAsync()).Result.ShouldBe(CloseGameResult.Closed);
    }

    [Fact]
    public async Task Segurada_durante_a_espera_e_ignorada()
    {
        _env.WaitGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _env.ClosesPolitely.Add(_game.Id);

        var first = HoldAsync();
        var second = await HoldAsync();
        _env.WaitGate.SetResult();

        second.Result.ShouldBe(CloseGameResult.Busy);
        (await first).Result.ShouldBe(CloseGameResult.Closed);
    }

    [Fact]
    public void Construtor_recusa_nulos()
    {
        var reader = new SessionStatusReader(_store);

        Should.Throw<ArgumentNullException>(() => new CloseGameService(null!, _env, _settings, reader, _live));
        Should.Throw<ArgumentNullException>(() => new CloseGameService(_env, null!, _settings, reader, _live));
        Should.Throw<ArgumentNullException>(() => new CloseGameService(_env, _env, null!, reader, _live));
        Should.Throw<ArgumentNullException>(() => new CloseGameService(_env, _env, _settings, null!, _live));
        Should.Throw<ArgumentNullException>(() => new CloseGameService(_env, _env, _settings, reader, null!));
    }
}
