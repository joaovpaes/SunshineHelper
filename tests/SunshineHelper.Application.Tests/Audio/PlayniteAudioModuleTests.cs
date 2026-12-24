using Shouldly;
using SunshineHelper.Application.Audio;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Features;
using SunshineHelper.Application.Playnite;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using Xunit;

namespace SunshineHelper.Application.Tests.Audio;

public class PlayniteAudioModuleTests
{
    private readonly FakeMixer _mixer = new();
    private readonly FakeGameSignal _game = new();
    private readonly FakeNote _note = new();
    private readonly FakeFlags _flags = new(on: true);

    [Fact]
    public async Task Interruptor_desligado_nao_vigia_nem_muda_nada()
    {
        _flags.On = false;
        _game.IsOpen = true;
        var module = NewModule();

        var snapshot = await module.CaptureAsync(Token);
        var applied = await module.ApplyAsync(new DesiredEnvironment(), Token);

        applied.Status.ShouldBe(ApplyStatus.NothingToDo);
        _game.Watching.ShouldBeFalse();
        _mixer.Muted.ShouldBeFalse();
        _note.Exists.ShouldBeFalse();
        (await module.RevertAsync(snapshot, Token)).Reverted.ShouldBeTrue();
    }

    [Fact]
    public async Task Capture_nao_mexe_no_mixer_e_Apply_sem_jogo_so_liga_a_vigia()
    {
        var module = NewModule();

        await module.CaptureAsync(Token);
        _mixer.Calls.ShouldBeEmpty();

        var applied = await module.ApplyAsync(new DesiredEnvironment(), Token);

        applied.Status.ShouldBe(ApplyStatus.Changed);
        _game.Watching.ShouldBeTrue();
        _mixer.Muted.ShouldBeFalse();
        _note.Exists.ShouldBeFalse();
    }

    [Fact]
    public async Task Jogo_abriu_grava_a_nota_antes_de_silenciar()
    {
        var module = NewModule();
        await module.ApplyAsync(new DesiredEnvironment(), Token);

        _game.Open();

        _mixer.Muted.ShouldBeTrue();
        _mixer.NoteExistedWhenMuting.ShouldBeTrue();
        _note.Exists.ShouldBeTrue();
    }

    [Fact]
    public async Task Jogo_ja_aberto_ao_ligar_a_vigia_silencia_na_hora()
    {
        _game.IsOpen = true;
        var module = NewModule();

        await module.ApplyAsync(new DesiredEnvironment(), Token);

        _mixer.Muted.ShouldBeTrue();
        _note.Exists.ShouldBeTrue();
    }

    [Fact]
    public async Task Jogo_fechou_tira_o_mudo_e_apaga_a_nota()
    {
        var module = NewModule();
        await module.ApplyAsync(new DesiredEnvironment(), Token);
        _game.Open();

        _game.Close();

        _mixer.Muted.ShouldBeFalse();
        _note.Exists.ShouldBeFalse();
    }

    [Fact]
    public async Task Mudo_da_pessoa_nao_e_tocado_nem_anotado()
    {
        _mixer.Muted = true;
        var module = NewModule();
        await module.ApplyAsync(new DesiredEnvironment(), Token);

        _game.Open();
        _game.Close();
        var reverted = await module.RevertAsync(await module.CaptureAsync(Token), Token);

        _mixer.Muted.ShouldBeTrue();
        _note.Exists.ShouldBeFalse();
        _mixer.Calls.ShouldNotContain("set:False");
        reverted.Reverted.ShouldBeTrue();
    }

    [Fact]
    public async Task Revert_no_fim_da_transmissao_tira_o_mudo_para_a_vigia_e_apaga_a_nota()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(new DesiredEnvironment(), Token);
        _game.Open();

        var reverted = await module.RevertAsync(snapshot, Token);

        reverted.Reverted.ShouldBeTrue();
        _mixer.Muted.ShouldBeFalse();
        _note.Exists.ShouldBeFalse();
        _game.Watching.ShouldBeFalse();
    }

    [Fact]
    public async Task Playnite_fechado_no_Revert_mantem_a_nota_para_a_recuperacao()
    {
        var module = NewModule();
        var snapshot = await module.CaptureAsync(Token);
        await module.ApplyAsync(new DesiredEnvironment(), Token);
        _game.Open();
        _mixer.HasSession = false;

        var reverted = await module.RevertAsync(snapshot, Token);

        reverted.Reverted.ShouldBeTrue();
        _note.Exists.ShouldBeTrue();

        _mixer.HasSession = true;
        await module.RecoverAsync();

        _mixer.Muted.ShouldBeFalse();
        _note.Exists.ShouldBeFalse();
    }

    [Fact]
    public async Task Som_novo_do_Playnite_com_o_jogo_aberto_nao_tira_o_mudo()
    {
        var module = NewModule();
        await module.ApplyAsync(new DesiredEnvironment(), Token);
        _game.Open();
        _mixer.Muted = false; // A new audio session of Playnite, behind the game, comes without the mute.

        await module.RecoverAsync();

        _mixer.Muted.ShouldBeTrue();
        _note.Exists.ShouldBeTrue();

        _game.Close();

        _mixer.Muted.ShouldBeFalse();
        _note.Exists.ShouldBeFalse();
    }

    [Fact]
    public async Task Som_novo_com_o_jogo_aberto_e_erro_do_Core_Audio_vira_aviso()
    {
        var log = new ListLog();
        var module = NewModule(log);
        await module.ApplyAsync(new DesiredEnvironment(), Token);
        _game.Open();
        _mixer.Throw = true;

        await module.RecoverAsync();

        log.Warnings.ShouldBe(1);
        _note.Exists.ShouldBeTrue();
    }

    [Fact]
    public async Task Recuperacao_sem_nota_nao_mexe_no_mixer()
    {
        var module = NewModule();

        await module.RecoverAsync();

        _mixer.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Recuperacao_com_interruptor_desligado_ainda_desfaz_o_mudo_que_o_app_pos()
    {
        _note.Exists = true;
        _mixer.Muted = true;
        _flags.On = false;
        var module = NewModule();

        await module.RecoverAsync();

        _mixer.Muted.ShouldBeFalse();
        _note.Exists.ShouldBeFalse();
    }

    [Fact]
    public async Task Recuperacao_com_nota_registra_no_log_que_desfez_o_mudo()
    {
        _note.Exists = true;
        _mixer.Muted = true;
        var log = new ListLog();
        var module = NewModule(log);

        await module.RecoverAsync();

        log.Messages.ShouldContain(m => m.Contains("mudo do Playnite desfeito", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Recuperacao_sem_sessao_do_Playnite_registra_no_log_que_espera()
    {
        _note.Exists = true;
        _mixer.Muted = true;
        _mixer.HasSession = false;
        var log = new ListLog();
        var module = NewModule(log);

        await module.RecoverAsync();

        _note.Exists.ShouldBeTrue();
        log.Messages.ShouldContain(m => m.Contains("sem sessão de áudio do Playnite", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Recuperacao_sem_nota_nao_escreve_no_log()
    {
        var log = new ListLog();
        var module = NewModule(log);

        await module.RecoverAsync();

        log.Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task Erro_do_Core_Audio_vira_aviso_e_nao_derruba()
    {
        var log = new ListLog();
        var module = NewModule(log);
        await module.ApplyAsync(new DesiredEnvironment(), Token);
        _mixer.Throw = true;

        Should.NotThrow(() => _game.Open());

        log.Warnings.ShouldBeGreaterThan(0);
        var reverted = await module.RevertAsync(await module.CaptureAsync(Token), Token);
        reverted.Reverted.ShouldBeTrue();
    }

    [Fact]
    public async Task Revert_com_versao_de_snapshot_desconhecida_falha_com_mensagem()
    {
        var module = NewModule();

        var reverted = await module.RevertAsync(new ModuleSnapshot { PayloadVersion = 99 }, Token);

        reverted.Reverted.ShouldBeFalse();
    }

    [Fact]
    public async Task O_log_diz_quando_silenciou_e_quando_tirou_o_mudo_e_em_quantas_sessoes()
    {
        _mixer.Sessions = 2;
        var log = new ListLog();
        var module = NewModule(log);
        await module.ApplyAsync(new DesiredEnvironment(), Token);

        _game.Open();
        _mixer.Sessions = 1;
        _game.Close();

        log.Messages.ShouldContain("Playnite silenciado durante o jogo (sessões de áudio: 2).");
        log.Messages.ShouldContain("Mudo do Playnite tirado (sessões de áudio: 1).");
    }

    private PlayniteAudioModule NewModule(IDiagnosticLog? log = null)
    {
        _mixer.NoteProbe = () => _note.Exists;
        return new(_mixer, _game, _note, _flags, log ?? NullDiagnosticLog.Instance);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed class FakeFlags(bool on) : IFeatureFlags
    {
        public bool On { get; set; } = on;

        public bool IsEnabled(string key) => On && key == FeatureCatalog.MutePlayniteDuringGameKey;
    }

    private sealed class FakeNote : IPlayniteMuteNote
    {
        public bool Exists { get; set; }

        bool IPlayniteMuteNote.Exists() => Exists;

        public void Write() => Exists = true;

        public void Delete() => Exists = false;
    }

    private sealed class FakeGameSignal : IPlayniteGameReader
    {
        private Action? _changed;

        public bool IsOpen { get; set; }

        public bool Watching => _changed is not null;

        public bool GameIsOpen() => IsOpen;

        /// <summary>The mute never asks which game: only whether one is open.</summary>
        public PlayniteGameRecord? GameThatMayBeOpen() => throw new NotSupportedException();

        public IDisposable Watch(Action changed)
        {
            _changed = changed;
            return new Stop(this);
        }

        public void Open()
        {
            IsOpen = true;
            _changed?.Invoke();
        }

        public void Close()
        {
            IsOpen = false;
            _changed?.Invoke();
        }

        private sealed class Stop(FakeGameSignal owner) : IDisposable
        {
            public void Dispose() => owner._changed = null;
        }
    }

    private sealed class FakeMixer : IPlayniteMixer
    {
        public List<string> Calls { get; } = [];

        public bool Muted { get; set; }

        public bool HasSession { get; set; } = true;

        public int Sessions { get; set; } = 1;

        public bool Throw { get; set; }

        public bool NoteExistedWhenMuting { get; set; }

        public Func<bool>? NoteProbe { get; set; }

        public PlayniteMixerState Read()
        {
            Calls.Add("read");
            ThrowIfBroken();
            return !HasSession ? PlayniteMixerState.NoSession : Muted ? PlayniteMixerState.Muted : PlayniteMixerState.NotMuted;
        }

        public int SetMuted(bool muted)
        {
            Calls.Add($"set:{muted}");
            ThrowIfBroken();
            if (!HasSession)
            {
                return 0;
            }

            if (muted)
            {
                NoteExistedWhenMuting = NoteProbe?.Invoke() ?? true;
            }

            Muted = muted;
            return Sessions;
        }

        private void ThrowIfBroken()
        {
            if (Throw)
            {
                throw new InvalidOperationException("Core Audio");
            }
        }
    }

    private sealed class ListLog : IDiagnosticLog
    {
        public int Warnings { get; private set; }

        public List<string> Messages { get; } = [];

        public void Write(DiagnosticLevel level, string area, string message)
        {
            Messages.Add(message);
            if (level == DiagnosticLevel.Warning)
            {
                Warnings++;
            }
        }
    }
}
