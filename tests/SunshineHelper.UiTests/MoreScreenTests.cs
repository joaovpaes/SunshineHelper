using System.Text.Json;
using FlaUI.Core.AutomationElements;
using Shouldly;
using Xunit;

namespace SunshineHelper.UiTests;

/// <summary>
/// TA6b: the screens TA6a left out, through the real window: Perfis in full (modes, resolution, HDR, FPS, delay),
/// Controle, Atalhos, Launcher and fechar jogo (tela Geral) and Log with the diagnostic package. Same rule as
/// <see cref="ScreenTests"/>: check that a message appears and what lands in settings.json, never the wording.
/// </summary>
[Collection(AppDefinition.Name)]
public class MoreScreenTests(AppFixture app)
{
    private static void RequireDesktop() =>
        Assert.SkipUnless(AppFixture.Enabled, "Mexe no settings.json de verdade; só roda onde " + AppFixture.EnableVariable + "=1.");

    // The mode boxes list FollowClient, Fixed, Leave in this order (MainWindow.xaml).
    private const int Fixed = 1;
    private const int Leave = 2;

    private static JsonElement ProfileNamed(string settingsJson, string name)
    {
        using var document = JsonDocument.Parse(settingsJson);
        foreach (var profile in document.RootElement.GetProperty("profiles").EnumerateArray())
        {
            if (profile.GetProperty("name").GetString() == name)
            {
                return profile.Clone();
            }
        }

        throw new InvalidOperationException($"No profile named '{name}' in settings.json.");
    }

    [Fact]
    public void Perfil_completo_recusa_valor_ruim_e_grava_resolucao_hdr_fps_e_atraso()
    {
        RequireDesktop();
        const string name = "TA6b completo";
        app.Open("NavProfiles");
        app.Find("NewProfileButton").AsButton().Invoke();
        app.Find("ProfileNameBox").AsTextBox().Text = name;

        // The value boxes only matter in "Fixed value" mode.
        app.Find("ResolutionModeBox").AsComboBox().Select(Leave);
        app.Find("ResolutionBox").IsEnabled.ShouldBeFalse();
        app.Find("ResolutionModeBox").AsComboBox().Select(Fixed);
        app.Find("ResolutionBox").IsEnabled.ShouldBeTrue();

        // A resolution that is not WIDTHxHEIGHT is refused and nothing is written.
        app.Find("ResolutionBox").AsTextBox().Text = "tela grande";
        app.Find("SaveProfileButton").AsButton().Invoke();
        string badResolution = app.TextOf("ProfilesMessage");
        badResolution.ShouldNotBeNullOrWhiteSpace();
        AppFixture.WaitForSettings(t => t.Contains(name, StringComparison.Ordinal)).ShouldNotContain(name);

        // A good resolution, but FPS 0 is refused with another message.
        app.Find("ResolutionBox").AsTextBox().Text = "1920x1080";
        app.Find("FpsModeBox").AsComboBox().Select(Fixed);
        app.Find("FpsBox").AsTextBox().Text = "0";
        app.Find("SaveProfileButton").AsButton().Invoke();
        string badFps = app.TextOf("ProfilesMessage");
        badFps.ShouldNotBeNullOrWhiteSpace();
        badFps.ShouldNotBe(badResolution);
        AppFixture.WaitForSettings(t => t.Contains(name, StringComparison.Ordinal)).ShouldNotContain(name);

        // Everything good: saved and read back from the file.
        app.Find("FpsBox").AsTextBox().Text = "60";
        app.Find("HdrModeBox").AsComboBox().Select(Fixed);
        app.Find("HdrOnBox").AsCheckBox().IsChecked = true;
        app.Find("RevertOnDisconnectBox").AsCheckBox().IsChecked = true;
        app.Find("ProfileDelayBox").AsTextBox().Text = "2500";
        app.Find("SaveProfileButton").AsButton().Invoke();
        string saved = AppFixture.WaitForSettings(t => t.Contains(name, StringComparison.Ordinal));

        var profile = ProfileNamed(saved, name);
        var display = profile.GetProperty("display");
        display.GetProperty("resolution").GetProperty("mode").GetString().ShouldBe("fixed");
        var size = display.GetProperty("resolution").GetProperty("fixedValue");
        size.GetProperty("width").GetInt32().ShouldBe(1920);
        size.GetProperty("height").GetInt32().ShouldBe(1080);
        display.GetProperty("fpsLimit").GetProperty("fixedValue").GetInt32().ShouldBe(60);
        display.GetProperty("hdr").GetProperty("fixedValue").GetBoolean().ShouldBeTrue();
        profile.GetProperty("revertOnDisconnect").GetBoolean().ShouldBeTrue();
        profile.GetProperty("launcherDelayMs").GetInt32().ShouldBe(2500);

        // Cleaning up: the profile goes away (the confirmation is a real message box).
        app.Find("DeleteProfileButton").AsButton().Invoke();
        app.WaitForModalWindow().FindFirstDescendant(cf => cf.ByAutomationId("6"))!.AsButton().Invoke();
        AppFixture.WaitForSettings(t => !t.Contains(name, StringComparison.Ordinal)).ShouldNotContain(name);
    }

    [Fact]
    public void Tela_Controle_mostra_o_estado_e_os_combos()
    {
        RequireDesktop();
        app.Open("NavController");

        // No gamepad on the runner: the screen still says so, and the combo editors are built.
        app.TextOf("ControllerStatusText").ShouldNotBeNullOrWhiteSpace();
        app.Find("ControllerHost").FindAllDescendants().Length.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Atalho_novo_sem_nome_ou_sem_tecla_e_recusado_e_completo_e_salvo()
    {
        RequireDesktop();
        const string name = "TA6b atalho";
        app.Open("NavShortcuts");
        app.Find("AddShortcutButton").AsButton().Invoke();

        // No name: refused. A name but no key (only a modifier): refused with another message.
        app.Find("SaveShortcutButton").AsButton().Invoke();
        string noName = app.TextOf("ShortcutEditorError");
        noName.ShouldNotBeNullOrWhiteSpace();

        app.Find("ShortcutNameBox").AsTextBox().Text = name;
        app.Find("ShortcutCtrlBox").AsCheckBox().IsChecked = true;
        app.Find("SaveShortcutButton").AsButton().Invoke();
        string noKey = app.TextOf("ShortcutEditorError");
        noKey.ShouldNotBeNullOrWhiteSpace();
        noKey.ShouldNotBe(noName);
        AppFixture.WaitForSettings(t => t.Contains(name, StringComparison.Ordinal)).ShouldNotContain(name);

        // With a key the preview follows and the shortcut is saved.
        app.Find("ShortcutKeyBox").AsComboBox().Select("F4");
        app.TextOf("ShortcutPreview").ShouldContain("F4");
        app.Find("SaveShortcutButton").AsButton().Invoke();
        string saved = AppFixture.WaitForSettings(t => t.Contains(name, StringComparison.Ordinal));
        saved.ShouldContain(name);
        saved.ShouldContain("Ctrl");
        app.Find("ShortcutsList").FindFirstDescendant(cf => cf.ByName(name)).ShouldNotBeNull();
    }

    [Fact]
    public void Launcher_grava_nomes_e_atraso_e_recusa_atraso_invalido()
    {
        RequireDesktop();
        app.Open("NavGeneral");

        // A delay that is not a number is refused and nothing is written.
        app.Find("LauncherDelayBox").AsTextBox().Text = "muito";
        app.Find("SaveLauncherButton").AsButton().Invoke();
        string refused = app.TextOf("GeneralMessage");
        refused.ShouldNotBeNullOrWhiteSpace();

        // Names come back normalised (".exe" dropped, one per line) and the delay is stored.
        app.Find("LauncherNamesBox").AsTextBox().Text = "ta6bplaynite.exe; ta6bother";
        app.Find("LauncherDelayBox").AsTextBox().Text = "1234";
        app.Find("SaveLauncherButton").AsButton().Invoke();
        string saved = AppFixture.WaitForSettings(t => t.Contains("ta6bplaynite", StringComparison.Ordinal));

        using var document = JsonDocument.Parse(saved);
        var names = document.RootElement.GetProperty("launcher").GetProperty("processNames")
            .EnumerateArray().Select(n => n.GetString()).ToList();
        names.ShouldBe(["ta6bplaynite", "ta6bother"]);
        document.RootElement.GetProperty("timing").GetProperty("launcherDelayMs").GetInt32().ShouldBe(1234);
        app.TextOf("GeneralMessage").ShouldNotBe(refused);
        app.TextOf("LauncherNamesBox").ShouldNotContain(".exe");
    }

    [Fact]
    public void Fechar_jogo_liga_pela_caixa_e_fica_no_settings_json()
    {
        RequireDesktop();
        app.Open("NavGeneral");

        var box = app.Find("CloseGameBox").AsCheckBox();

        // Turn it on: the message changes and controller.closeGame.enabled is true in the file.
        string before = app.TextOf("GeneralMessage");
        box.IsChecked = true;
        string on = AppFixture.WaitForSettings(t => CloseGameEnabled(t));
        CloseGameEnabled(on).ShouldBeTrue();
        app.TextOf("GeneralMessage").ShouldNotBe(before);

        // And off again, so later tests see the same screen.
        box.IsChecked = false;
        AppFixture.WaitForSettings(t => !CloseGameEnabled(t));
        CloseGameEnabled(File.ReadAllText(AppFixture.SettingsPath)).ShouldBeFalse();
    }

    private static bool CloseGameEnabled(string settingsJson)
    {
        using var document = JsonDocument.Parse(settingsJson);
        return document.RootElement.GetProperty("controller").GetProperty("closeGame").GetProperty("enabled").GetBoolean();
    }

    [Fact]
    public void Log_filtra_so_problemas_e_o_pacote_aparece_com_o_que_foi_escondido()
    {
        RequireDesktop();
        app.Open("NavLog");
        app.Find("LogViewBox").ShouldNotBeNull();

        // The filter only changes what is shown; the box stays there either way.
        var onlyProblems = app.Find("LogOnlyProblemsBox").AsCheckBox();
        onlyProblems.IsChecked = true;
        app.Find("LogViewBox").ShouldNotBeNull();
        onlyProblems.IsChecked = false;

        // The package is made off the window's thread; the result panel shows where it went and what was hidden.
        app.Find("PackageButton").AsButton().Invoke();
        app.FindOrNull("PackageResult", seconds: 90).ShouldNotBeNull("the package should be reported on the Log screen");
        app.TextOf("PackageMessage").ShouldNotBeNullOrWhiteSpace();
        app.TextOf("PackageHiddenText").ShouldNotBeNullOrWhiteSpace();
    }
}
