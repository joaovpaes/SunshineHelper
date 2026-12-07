using Shouldly;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Infrastructure.Fps;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.Fps;

/// <summary>
/// TA2b: the FPS module end to end against a fake RTSS in a folder (the
/// <c>SUNSHINEHELPER_FAKE_RTSS_DIR</c> hook), so capture, apply, revert, "RTSS not installed" and
/// "no permission" run on the CI runner. Closes the pr-6 scripts. The real <c>RTSSHooks64.dll</c>
/// and the OSD stay for the tablet (AP4). The variable is process-wide, so these tests set and clear
/// it only inside this class, which xUnit runs one test at a time.
/// </summary>
public sealed class RtssFakeProfileTests : IDisposable
{
    private const string Variable = "SUNSHINEHELPER_FAKE_RTSS_DIR";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "sh-fake-rtss-" + Guid.NewGuid().ToString("N"));
    private readonly RtssFpsLimitModule _module = new();

    public RtssFakeProfileTests()
    {
        Directory.CreateDirectory(_directory);
        Environment.SetEnvironmentVariable(Variable, _directory);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(Variable, null);
        string profile = RtssProfileAccess.GlobalProfilePath(_directory);
        if (File.Exists(profile))
        {
            File.SetAttributes(profile, FileAttributes.Normal);
        }

        Directory.Delete(_directory, recursive: true);
    }

    private string ProfilePath => RtssProfileAccess.GlobalProfilePath(_directory);

    private void SeedLimit(int value) => WriteLimit(value);

    private void WriteLimit(int value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ProfilePath)!);
        File.WriteAllText(ProfilePath, "FramerateLimit=" + value.ToString(System.Globalization.CultureInfo.InvariantCulture) + Environment.NewLine);
    }

    private int ReadLimit()
    {
        string line = File.ReadAllLines(ProfilePath).Single(l => l.StartsWith("FramerateLimit=", StringComparison.Ordinal));
        return int.Parse(line["FramerateLimit=".Length..], System.Globalization.CultureInfo.InvariantCulture);
    }

    private static Task<ApplyOutcome> ApplyAsync(RtssFpsLimitModule module, int limit)
        => module.ApplyAsync(new DesiredEnvironment { FpsLimit = limit }, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Captura_guarda_o_limite_atual()
    {
        SeedLimit(144);

        var snapshot = await _module.CaptureAsync(TestContext.Current.CancellationToken);

        snapshot.Payload!["installed"]!.GetValue<bool>().ShouldBeTrue();
        snapshot.Payload["framerateLimit"]!.GetValue<int>().ShouldBe(144);
    }

    [Fact]
    public async Task Aplicar_muda_o_limite_e_reverter_devolve_o_de_antes()
    {
        SeedLimit(144);
        var snapshot = await _module.CaptureAsync(TestContext.Current.CancellationToken);

        var applied = await ApplyAsync(_module, 60);
        ReadLimit().ShouldBe(60);
        var reverted = await _module.RevertAsync(snapshot, TestContext.Current.CancellationToken);

        applied.Status.ShouldBe(ApplyStatus.Changed);
        reverted.Reverted.ShouldBeTrue();
        ReadLimit().ShouldBe(144);
    }

    [Fact]
    public async Task Sem_limite_e_o_zero_do_RTSS_e_tambem_volta()
    {
        SeedLimit(90);
        var snapshot = await _module.CaptureAsync(TestContext.Current.CancellationToken);

        (await ApplyAsync(_module, 0)).Status.ShouldBe(ApplyStatus.Changed);
        ReadLimit().ShouldBe(0);

        (await _module.RevertAsync(snapshot, TestContext.Current.CancellationToken)).Reverted.ShouldBeTrue();
        ReadLimit().ShouldBe(90);
    }

    [Fact]
    public async Task Perfil_ainda_nao_criado_conta_como_sem_limite()
    {
        var snapshot = await _module.CaptureAsync(TestContext.Current.CancellationToken);

        snapshot.Payload!["framerateLimit"]!.GetValue<int>().ShouldBe(0);
    }

    [Fact]
    public async Task RTSS_nao_instalado_captura_sem_erro_e_aplicar_falha_explicando()
    {
        Environment.SetEnvironmentVariable(Variable, Path.Combine(_directory, "nao-existe"));

        var snapshot = await _module.CaptureAsync(TestContext.Current.CancellationToken);
        var applied = await ApplyAsync(_module, 60);
        var reverted = await _module.RevertAsync(snapshot, TestContext.Current.CancellationToken);

        snapshot.Payload!["installed"]!.GetValue<bool>().ShouldBeFalse();
        applied.Status.ShouldBe(ApplyStatus.Failed);
        applied.ErrorMessage!.ShouldContain("RTSS");
        reverted.Reverted.ShouldBeTrue();
    }

    [Fact]
    public async Task Perfil_sem_permissao_de_escrita_falha_com_o_motivo_real_e_nao_diz_aplicado()
    {
        SeedLimit(144);
        File.SetAttributes(RtssProfileAccess.GlobalProfilePath(_directory), FileAttributes.ReadOnly);

        var applied = await ApplyAsync(_module, 60);

        applied.Status.ShouldBe(ApplyStatus.Failed);
        applied.ErrorMessage!.ShouldContain("Reparar");
        ReadLimit().ShouldBe(144);
    }

    [Fact]
    public async Task Reverter_sem_permissao_com_o_limite_ja_no_valor_capturado_da_certo()
    {
        SeedLimit(144);
        var snapshot = await _module.CaptureAsync(TestContext.Current.CancellationToken);
        File.SetAttributes(RtssProfileAccess.GlobalProfilePath(_directory), FileAttributes.ReadOnly);

        var reverted = await _module.RevertAsync(snapshot, TestContext.Current.CancellationToken);

        reverted.Reverted.ShouldBeTrue();
    }

    [Fact]
    public async Task Reverter_sem_permissao_com_o_limite_diferente_falha_explicando()
    {
        SeedLimit(144);
        var snapshot = await _module.CaptureAsync(TestContext.Current.CancellationToken);
        (await ApplyAsync(_module, 60)).Status.ShouldBe(ApplyStatus.Changed);
        File.SetAttributes(RtssProfileAccess.GlobalProfilePath(_directory), FileAttributes.ReadOnly);

        var reverted = await _module.RevertAsync(snapshot, TestContext.Current.CancellationToken);

        reverted.Reverted.ShouldBeFalse();
    }

    [Fact]
    public async Task RTSS_instalado_na_captura_e_sumido_na_volta_falha_explicando()
    {
        SeedLimit(144);
        var snapshot = await _module.CaptureAsync(TestContext.Current.CancellationToken);
        Environment.SetEnvironmentVariable(Variable, Path.Combine(_directory, "nao-existe"));

        var reverted = await _module.RevertAsync(snapshot, TestContext.Current.CancellationToken);

        reverted.Reverted.ShouldBeFalse();
    }
}
