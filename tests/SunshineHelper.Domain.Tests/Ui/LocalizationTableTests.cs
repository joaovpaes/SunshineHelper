using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace SunshineHelper.Domain.Tests.Ui;

/// <summary>The two string tables must define the same keys: a key missing from one
/// language would show up as empty text in the UI, and nothing else would notice.</summary>
public class LocalizationTableTests
{
    private const string Portuguese = "src/SunshineHelper.App/Localization/Strings.pt-BR.xaml";
    private const string English = "src/SunshineHelper.App/Localization/Strings.en.xaml";

    [Fact]
    public void As_duas_tabelas_tem_as_mesmas_chaves()
    {
        var pt = XamlDictionary.ReadTexts(Portuguese).Keys.Order().ToList();
        var en = XamlDictionary.ReadTexts(English).Keys.Order().ToList();

        en.ShouldBe(pt);
    }

    [Fact]
    public void Nenhuma_chave_fica_com_texto_vazio()
    {
        // ReadTexts already drops empty elements, so an empty one would show up as a
        // missing key against the other table; this also guards a file emptied wholesale.
        XamlDictionary.ReadTexts(Portuguese).ShouldNotBeEmpty();
        XamlDictionary.ReadTexts(English).ShouldNotBeEmpty();
    }

    [Fact]
    public void Toda_tela_da_navegacao_tem_titulo_e_descricao()
    {
        var pt = XamlDictionary.ReadTexts(Portuguese);

        foreach (var page in new[] { "Panel", "Profiles", "Devices", "Controller", "Log", "General" })
        {
            pt.ShouldContainKey($"Nav.{page}");
            pt.ShouldContainKey($"Page.{page}.Title");
            pt.ShouldContainKey($"Page.{page}.Description");
        }
    }

    [Fact]
    public void Toda_loja_da_cortina_tem_nome_nos_dois_idiomas()
    {
        // The curtain names a store by "Curtain.Launcher.<enum name>".
        var pt = XamlDictionary.ReadTexts(Portuguese);
        var en = XamlDictionary.ReadTexts(English);

        foreach (var name in Enum.GetNames<SunshineHelper.Domain.Transitions.CurtainLauncher>())
        {
            pt.ShouldContainKey($"Curtain.Launcher.{name}");
            en.ShouldContainKey($"Curtain.Launcher.{name}");

            // The "Game stores" card names it without the article.
            pt.ShouldContainKey($"General.Stores.Name.{name}");
            en.ShouldContainKey($"General.Stores.Name.{name}");
        }

        foreach (var detail in Enum.GetNames<SunshineHelper.Domain.Launcher.StoreDetail>())
        {
            pt.ShouldContainKey($"General.Stores.{detail}");
            en.ShouldContainKey($"General.Stores.{detail}");
        }
    }

    [Fact]
    public void Todo_botao_do_controle_tem_nome_nos_dois_idiomas()
    {
        // The Controller screen names a button by "Button.<enum name>".
        var pt = XamlDictionary.ReadTexts(Portuguese);
        var en = XamlDictionary.ReadTexts(English);

        foreach (var name in Enum.GetNames<SunshineHelper.Domain.Gamepad.GamepadButtons>().Where(n => n != "None"))
        {
            pt.ShouldContainKey($"Button.{name}");
            en.ShouldContainKey($"Button.{name}");
        }
    }

    [Theory]
    [InlineData(Portuguese)]
    [InlineData(English)]
    public void Os_analogicos_usam_os_nomes_do_Xbox(string table)
    {
        var texts = XamlDictionary.ReadTexts(table);

        texts["Button.LeftThumb"].ShouldBe("LS");
        texts["Button.RightThumb"].ShouldBe("RS");
        texts.Where(t => Regex.IsMatch(t.Value, @"\b[LR]3\b")).Select(t => t.Key).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(Portuguese)]
    [InlineData(English)]
    public void Aviso_ao_usuario_nao_traz_codigo_nem_nome_interno(string table)
    {
        // docs/regras/mensagens-ao-usuario.md (I27): a lay person reads these.
        var technical = new Regex(@"DISP_|0x[0-9A-Fa-f]+|app\.log|Exception|snapshot|module|módulo|'[a-z-]+'|[a-z]+-[a-z]+'");
        var notices = XamlDictionary.ReadTexts(table)
            .Where(t => t.Key.StartsWith("Notice.", StringComparison.Ordinal)
                || t.Key is "Overlay.AppliedWithWarnings" or "Overlay.ChangeFailed" or "Overlay.RestoreFailed")
            .ToList();

        notices.ShouldNotBeEmpty();
        notices.Where(t => technical.IsMatch(t.Value)).Select(t => t.Key).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(Portuguese)]
    [InlineData(English)]
    public void Nenhum_texto_manda_o_usuario_ler_o_log_ou_um_codigo(string table)
    {
        // docs/regras/mensagens-ao-usuario.md: the detail goes to the log, never to the person.
        var technical = new Regex(@"app\.log|[Vv]eja o log|[Ss]ee the log|\(c[oó]digo \{0\}\)|\(code \{0\}\)|^(Erro|Error): \{0\}");

        XamlDictionary.ReadTexts(table).Where(t => technical.IsMatch(t.Value)).Select(t => t.Key).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Cause.Access")]
    [InlineData("Cause.DiskFull")]
    [InlineData("Cause.File")]
    [InlineData("Cause.Windows")]
    [InlineData("Cause.InvalidValue")]
    [InlineData("Cause.Unknown")]
    public void Toda_causa_de_falha_tem_texto_nos_dois_idiomas(string key)
    {
        XamlDictionary.ReadTexts(Portuguese).ShouldContainKey(key);
        XamlDictionary.ReadTexts(English).ShouldContainKey(key);
    }

    [Theory]
    [InlineData("display")]
    [InlineData("hdr")]
    [InlineData("fps")]
    [InlineData("launcher")]
    [InlineData("playnite-audio")]
    [InlineData("playnite-desktop")]
    [InlineData("playnite-input")]
    [InlineData("playnite-session")]
    [InlineData("silent-launchers")]
    [InlineData("session-taskbar")]
    [InlineData("session-backdrop")]
    public void Todo_modulo_tem_nome_para_o_usuario(string moduleId)
    {
        XamlDictionary.ReadTexts(Portuguese).ShouldContainKey($"Notice.Module.{moduleId}");
        XamlDictionary.ReadTexts(English).ShouldContainKey($"Notice.Module.{moduleId}");
    }

    [Theory]
    [InlineData("TooFewButtons")]
    [InlineData("TooManyButtons")]
    [InlineData("StartAndBack")]
    [InlineData("SameAsOther")]
    [InlineData("HoldTooShort")]
    [InlineData("HoldTooLong")]
    public void Todo_aviso_de_combo_tem_texto_nos_dois_idiomas(string issue)
    {
        // The Controller screen names a warning by "Controller.Issue.<ComboIssue name>".
        XamlDictionary.ReadTexts(Portuguese).ShouldContainKey($"Controller.Issue.{issue}");
        XamlDictionary.ReadTexts(English).ShouldContainKey($"Controller.Issue.{issue}");
    }
}
