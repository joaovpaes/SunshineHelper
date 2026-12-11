using FlaUI.Core.AutomationElements;
using Shouldly;
using Xunit;

namespace SunshineHelper.UiTests;

/// <summary>
/// TA6: the app's screens through the real window (closes the "a automatizar → TA6" scripts: casca da interface,
/// tela Geral, tela Perfis). Texts come in the language of the machine, so the tests check that a message appears and
/// what lands in settings.json, not the wording.
/// </summary>
[Collection(AppDefinition.Name)]
public class ScreenTests(AppFixture app)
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

    [Fact]
    public void Perfil_sem_nome_e_recusado_e_com_nome_e_salvo_e_depois_excluido()
    {
        RequireDesktop();
        const string name = "TA6 tablet";
        app.Open("NavProfiles");

        // Blank form: refused, nothing written.
        app.Find("NewProfileButton").AsButton().Invoke();
        app.Find("SaveProfileButton").AsButton().Invoke();
        app.TextOf("ProfilesMessage").ShouldNotBeNullOrWhiteSpace();
        AppFixture.WaitForSettings(t => t.Contains(name, StringComparison.Ordinal)).ShouldNotContain(name);
        string refused = app.TextOf("ProfilesMessage");

        // With a name: saved and written to settings.json.
        app.Find("ProfileNameBox").AsTextBox().Text = name;
        app.Find("ProfileClientsBox").AsTextBox().Text = "ta6-tablet-client";
        app.Find("SaveProfileButton").AsButton().Invoke();
        string saved = AppFixture.WaitForSettings(t => t.Contains(name, StringComparison.Ordinal));
        saved.ShouldContain(name);
        saved.ShouldContain("ta6-tablet-client");
        app.TextOf("ProfilesMessage").ShouldNotBe(refused);

        // The profile is a card in the overview; "Edit profile" brings its form back, and it goes away when
        // deleted (the confirmation is a real message box).
        app.Find("ProfileBackButton").AsButton().Invoke();
        app.Find("ProfileList").FindFirstDescendant(cf => cf.ByName(name)).ShouldNotBeNull();
        app.Find("EditProfileButton").AsButton().Invoke();
        app.Find("DeleteProfileButton").AsButton().Invoke();
        app.WaitForModalWindow().FindFirstDescendant(cf => cf.ByAutomationId("6"))!.AsButton().Invoke(); // IDYES (the id is fixed by Windows)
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
