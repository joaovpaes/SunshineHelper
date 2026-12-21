using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Shouldly;
using Xunit;

namespace SunshineHelper.UiTests;

/// <summary>
/// TA6: the app's screens through the real window (closes the "a automatizar → TA6" scripts: casca da interface,
/// tela Geral, tela Perfis). Texts come in the language of the machine, so the tests check that a message appears and
/// what lands in settings.json, not the wording.
/// </summary>
[Collection(AppDefinition.Name)]
public class ScreenTests(AppFixture app) : PicturedTest
{
    private static void RequireDesktop() =>
        Assert.SkipUnless(AppFixture.Enabled, "Mexe no settings.json de verdade; só roda onde " + AppFixture.EnableVariable + "=1.");

    [Fact]
    public void Cada_item_do_menu_abre_a_sua_tela_e_so_ela()
    {
        RequireDesktop();

        // One control that only exists on each screen: a collapsed screen is not in the automation tree.
        var screens = new (string Nav, string Marker)[]
        {
            ("NavPanel", "StatusText"),
            ("NavProfiles", "ProfileList"),
            ("NavDevices", "DevicesMessage"),
            ("NavController", "ControllerStatusText"),
            ("NavShortcuts", "AddShortcutButton"),
            ("NavLog", "LogViewBox"),
            ("NavGeneral", "LanguageBox"),
        };

        var titles = new List<string>();
        foreach (var (nav, marker) in screens)
        {
            app.Open(nav);
            app.FindOrNull(marker).ShouldNotBeNull($"{nav} should show {marker}");
            foreach (var other in screens.Where(s => s.Marker != marker))
            {
                app.FindOrNull(other.Marker, seconds: 0).ShouldBeNull($"{nav} should hide {other.Marker}");
            }

            string title = app.TextOf("PageTitle");
            title.ShouldNotBeNullOrWhiteSpace();
            titles.Add(title);
        }

        titles.Distinct().Count().ShouldBe(screens.Length, "each screen has its own title");
    }

    /// <summary>UX3, L3: the menu and a button answer to the keyboard alone.</summary>
    [Fact]
    public void O_menu_e_os_botoes_respondem_ao_teclado()
    {
        RequireDesktop();
        app.Open("NavPanel");
        app.Main!.SetForeground();
        app.Find("NavPanel").Focus();

        Keyboard.Type(VirtualKeyShort.DOWN);
        app.FindOrNull("ProfileList").ShouldNotBeNull("the down arrow goes to Profiles");

        app.Find("NewProfileButton").Focus();
        Keyboard.Type(VirtualKeyShort.RETURN);
        app.FindOrNull("ProfileNameBox").ShouldNotBeNull("Enter presses the button in focus");
        app.Find("ProfileBackButton").Focus();
        Keyboard.Type(VirtualKeyShort.RETURN);

        app.Find("NavProfiles").Focus();
        Keyboard.Type(VirtualKeyShort.UP);
        app.FindOrNull("StatusText").ShouldNotBeNull("the up arrow goes back to the Panel");
    }

    [Fact]
    public void Perfil_sem_nome_e_recusado_e_com_nome_e_salvo_e_depois_excluido()
    {
        RequireDesktop();
        const string name = "TA6 tablet";
        app.Open("NavProfiles");

        // Blank form: there is nothing to save yet.
        app.Find("NewProfileButton").AsButton().Invoke();
        app.Find("SaveProfileButton").IsEnabled.ShouldBeFalse();

        // With a name: saved and written to settings.json.
        app.Find("ProfileNameBox").AsTextBox().Text = name;
        app.Find("ProfileClientsBox").AsTextBox().Text = "ta6-tablet-client";
        app.Find("SaveProfileButton").AsButton().Invoke();
        string saved = AppFixture.WaitForSettings(t => t.Contains(name, StringComparison.Ordinal));
        saved.ShouldContain(name);
        saved.ShouldContain("ta6-tablet-client");
        app.TextOf("ProfilesMessage").ShouldNotBeNullOrWhiteSpace();

        // The profile is a card in the overview, and it goes away when deleted from its editor.
        app.Find("ProfileBackButton").AsButton().Invoke();
        app.Find("ProfileList").FindFirstDescendant(cf => cf.ByName(name)).ShouldNotBeNull();
        app.DeleteProfile(name);
        AppFixture.WaitForSettings(t => !t.Contains(name, StringComparison.Ordinal)).ShouldNotContain(name);
    }

    [Fact]
    public void Idioma_e_caminho_do_log_ficam_no_settings_json()
    {
        RequireDesktop();
        app.Open("NavGeneral");

        // A path that is not whole is refused, and nothing is written.
        app.Find("LogPathBox").AsTextBox().Text = "not a log path";
        app.Find("SaveLogPathButton").AsButton().Invoke();
        string refused = app.TextOf("GeneralMessage");
        refused.ShouldNotBeNullOrWhiteSpace();

        // A whole path is saved (JSON doubles the backslashes).
        app.Find("LogPathBox").AsTextBox().Text = @"C:\ta6\sunshine.log";
        app.Find("SaveLogPathButton").AsButton().Invoke();
        AppFixture.WaitForSettings(t => t.Contains("sunshine.log", StringComparison.Ordinal)).ShouldContain("sunshine.log");
        app.TextOf("GeneralMessage").ShouldNotBe(refused);

        // Language last: switching it reloads the screen, which would overwrite a path typed meanwhile.
        // Choosing English is saved, and the screen text follows without a restart.
        app.Find("LanguageEnglish").Patterns.SelectionItem.Pattern.Select();
        AppFixture.WaitForSettings(t => t.Contains("\"language\": \"en\"", StringComparison.Ordinal))
            .ShouldContain("\"language\": \"en\"");
        app.TextOf("PageTitle").ShouldBe("General");
    }
}
