using Shouldly;
using SunshineHelper.Elevated.ElevatedClose;
using Xunit;

namespace SunshineHelper.Elevated.Tests.ElevatedClose;

public sealed class ElevatedCloseRequestTests
{
    private static readonly string[] _closeArgs = ["elevated-close", "close", "1234", "133000000000000000"];
    private static readonly string[] _killArgs = ["elevated-close", "kill", "8", "1"];
    private static readonly string[] _suspendArgs = ["elevated-close", "suspend", "8", "1"];
    private static readonly string[] _resumeArgs = ["elevated-close", "resume", "8", "1"];
    private static readonly string[] _focusArgs = ["elevated-close", "focus", "8", "1"];
    private static readonly string[] _badNumberArgs = ["elevated-close", "kill", "abc", "1"];

    [Fact]
    public void Le_um_pedido_de_fechar()
    {
        ElevatedCloseRequest.TryParse(_closeArgs, out var request).ShouldBeTrue();

        request.ShouldBe(new ElevatedCloseRequest(ElevatedCloseOperation.Close, 1234, 133000000000000000));
    }

    [Fact]
    public void Le_um_pedido_de_encerrar()
    {
        ElevatedCloseRequest.TryParse(_killArgs, out var request).ShouldBeTrue();

        request.ShouldBe(new ElevatedCloseRequest(ElevatedCloseOperation.Kill, 8, 1));
    }

    [Fact]
    public void Le_pedidos_de_congelar_e_soltar()
    {
        ElevatedCloseRequest.TryParse(_suspendArgs, out var suspend).ShouldBeTrue();
        suspend.ShouldBe(new ElevatedCloseRequest(ElevatedCloseOperation.Suspend, 8, 1));

        ElevatedCloseRequest.TryParse(_resumeArgs, out var resume).ShouldBeTrue();
        resume.ShouldBe(new ElevatedCloseRequest(ElevatedCloseOperation.Resume, 8, 1));
    }

    [Fact]
    public void Le_um_pedido_de_trazer_o_overlay_para_a_frente()
    {
        ElevatedCloseRequest.TryParse(_focusArgs, out var request).ShouldBeTrue();

        request.ShouldBe(new ElevatedCloseRequest(ElevatedCloseOperation.Focus, 8, 1));
    }

    [Fact]
    public void Le_um_pedido_de_congelar_e_trazer_o_overlay()
    {
        ElevatedCloseRequest.TryParse(["elevated-close", "suspend-focus", "8:12", "1:2"], out var request).ShouldBeTrue();

        request.ShouldBe(new ElevatedCloseRequest(ElevatedCloseOperation.SuspendAndFocus, 8, 1, 12, 2));
    }

    [Theory]
    [InlineData("suspend-focus", "8", "1")]
    [InlineData("suspend-focus", "8:12", "1")]
    [InlineData("suspend-focus", "8", "1:2")]
    [InlineData("suspend-focus", "8:12:13", "1:2:3")]
    [InlineData("suspend-focus", "8:0", "1:2")]
    [InlineData("suspend-focus", "8:12", "1:")]
    [InlineData("suspend-focus", ":12", "1:2")]
    [InlineData("suspend-focus", "8: 12", "1:2")]
    [InlineData("suspend-focus", "8:-12", "1:2")]
    [InlineData("suspend", "8:12", "1:2")]
    [InlineData("focus", "8:12", "1:2")]
    public void Recusa_pares_incompletos_ou_fora_do_lugar(string operation, string ids, string starts) =>
        ElevatedCloseRequest.TryParse(["elevated-close", operation, ids, starts], out _).ShouldBeFalse();

    [Fact]
    public void Recusa_sem_argumentos()
    {
        ElevatedCloseRequest.TryParse([], out var request).ShouldBeFalse();

        request.ShouldBeNull();
    }

    [Theory]
    [InlineData("elevated-close")]
    [InlineData("elevated-close|close|1234")]
    [InlineData("elevated-close|close|1234|5|install")]
    [InlineData("start|close|1234|5")]
    [InlineData("Elevated-Close|close|1234|5")]
    [InlineData("elevated-close|Close|1234|5")]
    [InlineData("elevated-close|terminate|1234|5")]
    [InlineData("elevated-close|Suspend|1234|5")]
    [InlineData("elevated-close|pause|1234|5")]
    [InlineData("elevated-close|Focus|1234|5")]
    [InlineData("elevated-close|focus|1234")]
    [InlineData("elevated-close|focus|1234|5|close")]
    [InlineData("elevated-close|close|0|5")]
    [InlineData("elevated-close|close|-12|5")]
    [InlineData("elevated-close|close|+12|5")]
    [InlineData("elevated-close|close| 12|5")]
    [InlineData("elevated-close|close|12 |5")]
    [InlineData("elevated-close|close|1,234|5")]
    [InlineData("elevated-close|close|0x10|5")]
    [InlineData("elevated-close|close|99999999999|5")]
    [InlineData("elevated-close|close|12|0")]
    [InlineData("elevated-close|close|12|-5")]
    [InlineData("elevated-close|close|12|abc")]
    [InlineData("elevated-close|close|12|")]
    [InlineData("elevated-close|close|12|5\" install")]
    public void Recusa_qualquer_outra_forma(string joinedArgs)
    {
        // Arguments joined with '|' because InlineData cannot take a string array as one value.
        string[] args = joinedArgs.Split('|');

        ElevatedCloseRequest.TryParse(args, out var request).ShouldBeFalse();

        request.ShouldBeNull();
    }

    [Fact]
    public void Argumentos_ruins_saem_com_o_codigo_proprio_sem_tocar_em_processo()
    {
        ElevatedCloseMode.Run(_badNumberArgs).ShouldBe((int)ElevatedCloseExitCode.BadArguments);
    }
}
