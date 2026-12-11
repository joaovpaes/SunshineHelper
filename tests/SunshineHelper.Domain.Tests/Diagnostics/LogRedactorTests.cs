using Shouldly;
using SunshineHelper.Domain.Diagnostics;
using Xunit;

namespace SunshineHelper.Domain.Tests.Diagnostics;

public class LogRedactorTests
{
    [Fact]
    public void CountHidden_conta_cada_tipo_de_marcador_do_texto()
    {
        var counts = LogRedactor.CountHidden("<ip> -> <ip> <mac> rikey=<redacted> <email> C:\\Users\\<user> on <pc> <pc> <pc> <steamid>");

        counts.ShouldBe(new HiddenCounts(Ips: 2, Macs: 1, Secrets: 1, Emails: 1, Users: 1, Machines: 3, SteamIds: 1));
        counts.Total.ShouldBe(10);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("nada escondido aqui <outro>")]
    public void CountHidden_sem_marcadores_conta_zero(string? text) =>
        LogRedactor.CountHidden(text).Total.ShouldBe(0);

    [Fact]
    public void Redact_oculta_enderecos_de_email() =>
        LogRedactor.Redact("account some.one+x@mail.example.com signed in").ShouldBe("account <email> signed in");

    [Fact]
    public void Redact_troca_enderecos_ip()
    {
        string result = LogRedactor.Redact("RAISE: 192.168.5.146:43597 :: VIDEO");

        result.ShouldBe("RAISE: <ip>:43597 :: VIDEO");
    }

    [Theory]
    [InlineData("device 00:1A:2b:3C:4d:5E ok", "device <mac> ok")]
    [InlineData("device 00-1A-2B-3C-4D-5E ok", "device <mac> ok")]
    public void Redact_troca_enderecos_mac(string input, string expected)
    {
        LogRedactor.Redact(input).ShouldBe(expected);
    }

    [Theory]
    [InlineData("rikey=ABCDEF0123456789&x=1", "rikey=<redacted>&x=1")]
    [InlineData("uniqueid -- 0123456789ABCDEF", "uniqueid -- <redacted>")]
    [InlineData("\"uniqueid\": \"0123456789ABCDEF\"", "\"uniqueid\": \"<redacted>\"")]
    [InlineData("RIKEY=abc", "RIKEY=<redacted>")]
    public void Redact_apaga_os_segredos_do_sunshine(string input, string expected)
    {
        LogRedactor.Redact(input).ShouldBe(expected);
    }

    [Theory]
    [InlineData("C:\\Users\\someuser\\OneDrive\\x.exe", "C:\\Users\\<user>\\OneDrive\\x.exe")]
    [InlineData("c:/users/maria/file", "c:/users/<user>/file")]
    public void Redact_esconde_o_nome_da_conta_do_windows(string input, string expected)
    {
        LogRedactor.Redact(input).ShouldBe(expected);
    }

    [Theory]
    [InlineData("password = hunter2", "password = <redacted>")]
    [InlineData("access_token: abc.def.ghi", "access_token: <redacted>")]
    [InlineData("\"api_key\": \"K-123\"", "\"api_key\": \"<redacted>\"")]
    [InlineData("secret=xyz;next", "secret=<redacted>;next")]
    public void Redact_apaga_senhas_e_tokens(string input, string expected)
    {
        LogRedactor.Redact(input).ShouldBe(expected);
    }

    [Theory]
    [InlineData("SteamLibrary#SteamLibrary:Returning Steam user ID: 76561198000000001", "SteamLibrary#SteamLibrary:Returning Steam user ID: <steamid>")]
    [InlineData("owner=76561200000000001;x", "owner=<steamid>;x")]
    [InlineData("C:\\Steam\\userdata\\123456789\\config", "C:\\Steam\\userdata\\<steamid>\\config")]
    [InlineData("d:/games/steam/userdata/42/config", "d:/games/steam/userdata/<steamid>/config")]
    [InlineData("logged on [U:1:123456789] ok", "logged on <steamid> ok")]
    public void Redact_esconde_o_id_do_usuario_da_steam(string input, string expected)
    {
        LogRedactor.Redact(input).ShouldBe(expected);
    }

    [Theory]
    [InlineData("rungameid/1091500")]
    [InlineData("ticks 1765611980000000012345")]
    public void Redact_nao_confunde_outros_numeros_com_o_id_da_steam(string text) =>
        LogRedactor.Redact(text).ShouldBe(text);

    [Fact]
    public void RedactNames_esconde_o_nome_do_pc_e_do_usuario_em_qualquer_lugar()
    {
        string result = LogRedactor.RedactNames("host DESKTOP-HOST01 user someuser; desktop-host01 again", "DESKTOP-HOST01", "someuser");

        result.ShouldBe("host <pc> user <user>; <pc> again");
    }

    [Fact]
    public void RedactNames_ignora_nomes_curtos_demais_para_nao_apagar_palavras_comuns()
    {
        LogRedactor.RedactNames("an app is open", "an", "is").ShouldBe("an app is open");
    }

    [Fact]
    public void Redact_nao_mexe_em_texto_comum_nem_em_versao_de_tres_numeros()
    {
        const string text = "apply module 'display': Changed, version 10.0.26100, 2560x1440";

        LogRedactor.Redact(text).ShouldBe(text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Redact_devolve_vazio_para_entrada_vazia(string? input)
    {
        LogRedactor.Redact(input).ShouldBeEmpty();
    }
}
