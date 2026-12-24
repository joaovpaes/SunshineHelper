using Shouldly;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Monitoring;
using SunshineHelper.Application.Tests.Channel;
using SunshineHelper.Application.Tests.Session;
using SunshineHelper.Domain.Monitoring;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Protocol;
using Xunit;

namespace SunshineHelper.Application.Tests.Monitoring;

public class SunshineSessionMonitorTests
{
    [Fact]
    public async Task Desconexao_simples_mantem_o_ambiente_por_padrao()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        var profile = TestProfiles.FollowClient(); // RevertOnDisconnect defaults to false
        using var handler = NewHandler(test, profile, out var settingsProvider);
        var monitor = NewMonitor(test, handler, settingsProvider);

        await test.Orchestrator.ApplyAsync(profile, TestProfiles.Request(), cancellationToken);
        test.Store.Exists().ShouldBeTrue();

        await monitor.HandleAsync(SunshineSessionEvent.ClientDisconnected, cancellationToken);
        await monitor.HandleAsync(SunshineSessionEvent.SessionEnded, cancellationToken);

        test.Store.Exists().ShouldBeTrue("uma desconexão simples não deveria reverter nada por padrão");
    }

    [Fact]
    public async Task Desconexao_com_RevertOnDisconnect_reverte_e_o_resume_reaplica()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        var profile = TestProfiles.FollowClient() with { RevertOnDisconnect = true };
        using var handler = NewHandler(test, profile, out var settingsProvider);
        var monitor = NewMonitor(test, handler, settingsProvider);

        await test.Orchestrator.ApplyAsync(profile, TestProfiles.Request(), cancellationToken);
        test.Store.Exists().ShouldBeTrue();

        await monitor.HandleAsync(SunshineSessionEvent.ClientDisconnected, cancellationToken);
        await monitor.HandleAsync(SunshineSessionEvent.SessionEnded, cancellationToken);

        test.Store.Exists().ShouldBeFalse("o perfil pediu para reverter já na desconexão");

        await monitor.HandleAsync(SunshineSessionEvent.Resumed, cancellationToken);

        test.Store.Exists().ShouldBeTrue("o /resume deveria reaplicar o perfil que foi revertido");
    }

    [Fact]
    public async Task Pausar_e_retomar_duas_vezes_reaplica_nas_duas()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        var profile = TestProfiles.FollowClient() with { RevertOnDisconnect = true };
        using var handler = NewHandler(test, profile, out var settingsProvider);
        var monitor = NewMonitor(test, handler, settingsProvider);

        await test.Orchestrator.ApplyAsync(profile, TestProfiles.Request(), cancellationToken);

        for (int pause = 1; pause <= 2; pause++)
        {
            await FeedAsync(monitor, SunshineSessionEvent.ClientDisconnected, SunshineSessionEvent.SessionEnded);
            test.Store.Exists().ShouldBeFalse($"a pausa {pause} deveria devolver o PC");

            // Sunshine logs CLIENT CONNECTED after a /resume as well (tests/fixtures/sunshine, phone).
            await FeedAsync(monitor, SunshineSessionEvent.Resumed, SunshineSessionEvent.ClientConnected);
            test.Store.Exists().ShouldBeTrue($"a retomada {pause} deveria reaplicar o perfil");
        }
    }

    [Fact]
    public async Task Resume_depois_de_encerrar_a_transmissao_pausada_nao_reaplica()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        var profile = TestProfiles.FollowClient() with { RevertOnDisconnect = true };
        using var handler = NewHandler(test, profile, out var settingsProvider);
        var monitor = NewMonitor(test, handler, settingsProvider);

        await test.Orchestrator.ApplyAsync(profile, TestProfiles.Request(), cancellationToken);
        await FeedAsync(monitor, SunshineSessionEvent.ClientDisconnected, SunshineSessionEvent.SessionEnded);

        // No "Session ended" follows a /cancel during a pause (tests/fixtures/sunshine, phone), and a /resume
        // is logged even when Sunshine refuses it for having nothing running.
        await FeedAsync(monitor, SunshineSessionEvent.CancelRequested, SunshineSessionEvent.Resumed);

        test.Store.Exists().ShouldBeFalse("a transmissão pausada foi encerrada; não há o que retomar");
    }

    [Fact]
    public async Task Retomar_outro_app_depois_de_o_pausado_fechar_sozinho_nao_reaplica()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        var profile = TestProfiles.FollowClient() with { RevertOnDisconnect = true };
        using var handler = NewHandler(test, profile, out var settingsProvider);
        var monitor = NewMonitor(test, handler, settingsProvider);

        await test.Orchestrator.ApplyAsync(profile, TestProfiles.Request(), cancellationToken);
        await FeedAsync(monitor, SunshineSessionEvent.ClientDisconnected, SunshineSessionEvent.SessionEnded);

        // Playnite closed during the pause: only the Undo Command says so, and the log has no /cancel
        // (seen in app.log, 2026-12-16).
        await handler.HandleAsync(new TriggerRequest { Op = TriggerOp.SessionEnd }, cancellationToken);

        // Another Sunshine app, without the trigger commands, is opened, paused and resumed.
        await FeedAsync(
            monitor,
            SunshineSessionEvent.ClientConnected,
            SunshineSessionEvent.ClientDisconnected,
            SunshineSessionEvent.SessionEnded,
            SunshineSessionEvent.Resumed);

        test.Store.Exists().ShouldBeFalse("o app retomado não é o que foi pausado com o perfil");
    }

    [Fact]
    public async Task Fim_no_log_avisa_mesmo_sem_nada_a_reverter()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        using var handler = NewHandler(test, TestProfiles.FollowClient(), out var settingsProvider);
        var monitor = NewMonitor(test, handler, settingsProvider);
        int ended = 0;
        monitor.StreamEnded += () => ended++;

        await monitor.HandleAsync(SunshineSessionEvent.ClientDisconnected, cancellationToken);
        await monitor.HandleAsync(SunshineSessionEvent.SessionEnded, cancellationToken);

        ended.ShouldBe(1);
    }

    [Fact]
    public async Task Resume_sem_nada_pendente_nao_faz_nada()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        var profile = TestProfiles.FollowClient();
        using var handler = NewHandler(test, profile, out var settingsProvider);
        var monitor = NewMonitor(test, handler, settingsProvider);

        await monitor.HandleAsync(SunshineSessionEvent.Resumed, cancellationToken);

        test.Store.Exists().ShouldBeFalse();
        test.Log.ShouldBeEmpty();
    }

    [Fact]
    public async Task Resume_com_sessao_ainda_aplicada_nao_reaplica_de_novo()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        var profile = TestProfiles.FollowClient();
        using var handler = NewHandler(test, profile, out var settingsProvider);
        var monitor = NewMonitor(test, handler, settingsProvider);

        await test.Orchestrator.ApplyAsync(profile, TestProfiles.Request(), cancellationToken);
        int applyCountBefore = test.StepsOf("apply").Split(',').Length;

        // No disconnect happened, so there is nothing to resume from — the environment
        // is already exactly what the profile wants.
        await monitor.HandleAsync(SunshineSessionEvent.Resumed, cancellationToken);

        test.Store.Exists().ShouldBeTrue();
        test.StepsOf("apply").Split(',').Length.ShouldBe(applyCountBefore);
    }

    [Fact]
    public async Task ClientConnected_limpa_o_sinal_pendente_antes_do_session_ended()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        var profile = TestProfiles.FollowClient() with { RevertOnDisconnect = true };
        using var handler = NewHandler(test, profile, out var settingsProvider);
        var monitor = NewMonitor(test, handler, settingsProvider);

        await test.Orchestrator.ApplyAsync(profile, TestProfiles.Request(), cancellationToken);

        // A disconnect immediately followed by a fresh connection, with "Session ended"
        // only arriving for the connection that is already back up — the monitor should
        // not treat this as the disconnect it saw a moment ago.
        await monitor.HandleAsync(SunshineSessionEvent.ClientDisconnected, cancellationToken);
        await monitor.HandleAsync(SunshineSessionEvent.ClientConnected, cancellationToken);
        await monitor.HandleAsync(SunshineSessionEvent.SessionEnded, cancellationToken);

        test.Store.Exists().ShouldBeTrue();
    }

    [Fact]
    public async Task Cancel_aciona_a_reversao_quando_o_pipe_ainda_nao_tinha_feito()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        var profile = TestProfiles.FollowClient();
        using var handler = NewHandler(test, profile, out var settingsProvider);
        var monitor = NewMonitor(test, handler, settingsProvider);

        await test.Orchestrator.ApplyAsync(profile, TestProfiles.Request(), cancellationToken);
        test.Store.Exists().ShouldBeTrue();

        await monitor.HandleAsync(SunshineSessionEvent.CancelRequested, cancellationToken);
        await monitor.HandleAsync(SunshineSessionEvent.SessionEnded, cancellationToken);

        test.Store.Exists().ShouldBeFalse("o /cancel é sempre uma reversão, com ou sem o Undo Command do pipe");
    }

    [Fact]
    public async Task Cancel_nao_falha_quando_o_pipe_ja_tinha_revertido()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        var profile = TestProfiles.FollowClient();
        using var handler = NewHandler(test, profile, out var settingsProvider);
        var monitor = NewMonitor(test, handler, settingsProvider);

        await test.Orchestrator.ApplyAsync(profile, TestProfiles.Request(), cancellationToken);

        // Simulates the Undo Command already having gone through the pipe before this
        // fallback ever sees the log line.
        await handler.HandleAsync(new TriggerRequest { Op = TriggerOp.SessionEnd }, cancellationToken);
        test.Store.Exists().ShouldBeFalse();

        await monitor.HandleAsync(SunshineSessionEvent.CancelRequested, cancellationToken);
        await monitor.HandleAsync(SunshineSessionEvent.SessionEnded, cancellationToken);

        test.Store.Exists().ShouldBeFalse("nada para reverter de novo; não deveria lançar nem recriar o snapshot");
    }

    [Fact]
    public async Task RunAsync_le_o_log_e_aciona_a_reversao_no_cancel()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        var profile = TestProfiles.FollowClient();
        using var handler = NewHandler(test, profile, out var settingsProvider);
        var source = new FakeSunshineLogSource(
        [
            "[2026-11-22 09:01:59.552]: Info: CLIENT CONNECTED",
            "[2026-11-22 09:02:33.736]: Debug: DESTINATION :: /cancel",
            "[2026-11-22 09:02:33.825]: Debug: Session ended",
        ]);
        var monitor = new SunshineSessionMonitor(source, handler, test.Store, settingsProvider);

        await test.Orchestrator.ApplyAsync(profile, TestProfiles.Request(), cancellationToken);

        await monitor.RunAsync(cancellationToken);

        test.Store.Exists().ShouldBeFalse();
    }

    // D-RETOMADA-OUTRO-APP, line by line: Playnite is paused and quit from Moonlight, then another Sunshine app,
    // without the trigger commands, is opened, paused and resumed.
    [Fact]
    public async Task RunAsync_retomar_outro_app_do_Sunshine_nao_aplica_perfil_nem_mostra_a_cortina()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        var profile = TestProfiles.FollowClient() with { RevertOnDisconnect = true };
        using var handler = NewHandler(test, profile, out var settingsProvider);
        int curtains = 0;
        handler.SessionApplying += (_, _, _) => curtains++;
        var source = new FakeSunshineLogSource(
            [
                "[2026-11-22 09:09:22.645]: Info: CLIENT CONNECTED",
                "[2026-11-22 09:09:39.998]: Info: CLIENT DISCONNECTED",
                "[2026-11-22 09:09:40.350]: Debug: Session ended",
                "[2026-11-22 09:10:03.372]: Debug: DESTINATION :: /cancel",
                "[2026-11-22 09:11:22.645]: Info: CLIENT CONNECTED",
                "[2026-11-22 09:11:39.998]: Info: CLIENT DISCONNECTED",
                "[2026-11-22 09:11:40.350]: Debug: Session ended",
                "[2026-11-22 09:11:48.354]: Debug: DESTINATION :: /resume",
                "[2026-11-22 09:11:49.649]: Info: CLIENT CONNECTED",
            ]);
        var monitor = new SunshineSessionMonitor(source, handler, test.Store, settingsProvider);

        await test.Orchestrator.ApplyAsync(profile, TestProfiles.Request(), cancellationToken);

        await monitor.RunAsync(cancellationToken);

        test.Store.Exists().ShouldBeFalse("o perfil é do Playnite, que já foi encerrado");
        curtains.ShouldBe(0, "a cortina de conexão só aparece quando o app aplica um perfil");
    }

    // D-LACO-PARA-NO-ERRO: the reading used to end for good, and with it every disconnect and resume until the app started again.
    [Fact]
    public async Task RunAsync_um_evento_que_falha_nao_para_a_leitura_do_log()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var test = new OrchestratorTest();
        var log = new ListDiagnosticLog();
        var profile = TestProfiles.FollowClient() with { RevertOnDisconnect = true };
        using var handler = NewHandler(test, profile, out var settingsProvider);
        handler.SessionStartApplied += () => throw new InvalidOperationException("broken");
        var source = new FakeSunshineLogSource(
            [
                "[2026-11-22 09:09:39.998]: Info: CLIENT DISCONNECTED",
                "[2026-11-22 09:09:40.350]: Debug: Session ended",
                "[2026-11-22 09:09:48.354]: Debug: DESTINATION :: /resume",
                "[2026-11-22 09:09:49.649]: Info: CLIENT CONNECTED",
                "[2026-11-22 09:11:39.998]: Info: CLIENT DISCONNECTED",
                "[2026-11-22 09:11:40.350]: Debug: Session ended",
            ]);
        var monitor = new SunshineSessionMonitor(source, handler, test.Store, settingsProvider, log);
        await test.Orchestrator.ApplyAsync(profile, TestProfiles.Request(), cancellationToken);

        await monitor.RunAsync(cancellationToken);

        test.Store.Exists().ShouldBeFalse("a segunda desconexão também tem que devolver o PC ao estado anterior");
        log.Entries.ShouldContain(entry =>
            entry.Level == DiagnosticLevel.Error
            && entry.Area == "monitor"
            && entry.Message.Contains(nameof(SunshineSessionEvent.Resumed), StringComparison.Ordinal)
            && entry.Message.Contains("broken", StringComparison.Ordinal));
    }

    /// <summary>Hands the monitor each event in the order Sunshine logs them.</summary>
    private static async Task FeedAsync(SunshineSessionMonitor monitor, params SunshineSessionEvent[] events)
    {
        foreach (var sunshineEvent in events)
        {
            await monitor.HandleAsync(sunshineEvent, TestContext.Current.CancellationToken);
        }
    }

    private static TriggerChannelHandler NewHandler(
        OrchestratorTest test, ClientProfile profile, out FakeCurrentSettingsProvider settingsProvider)
    {
        settingsProvider = new FakeCurrentSettingsProvider(Settings(profile));
        return new TriggerChannelHandler(test.Orchestrator, settingsProvider);
    }

    private static SunshineSessionMonitor NewMonitor(
        OrchestratorTest test, TriggerChannelHandler handler, FakeCurrentSettingsProvider settingsProvider) =>
        new(new FakeSunshineLogSource([]), handler, test.Store, settingsProvider);

    private static AppSettings Settings(ClientProfile profile) => new()
    {
        SchemaVersion = SettingsSchema.CurrentVersion,
        DefaultProfileId = profile.Id,
        Profiles = [profile],
    };
}
