using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Dashboard.Tests.Pages;

public class RegisterPage
{
    private readonly IPage _page;

    public RegisterPage(IPage page)
    {
        _page = page;
    }

    private ILocator VoornaamVeld => _page.Locator("#first-name");
    private ILocator AchternaamVeld => _page.Locator("#last-name");
    private ILocator EmailVeld => _page.Locator("#email");
    private ILocator AccountAanmakenKnop => _page.GetByRole(AriaRole.Button, new() { Name = "Account aanmaken" });
    private ILocator Bevestigingsdialoog => _page.GetByRole(AriaRole.Dialog, new() { Name = "Je account is aangemaakt" });
    private ILocator GebruikersnaamVeld => _page.Locator("#created-username");
    private ILocator WachtwoordVeld => _page.Locator("#created-password");
    private ILocator BevestigKnop => _page.GetByRole(AriaRole.Button, new() { Name = "OK" });

    public async Task NavigeerNaarRegistratiePaginaAsync()
    {
        await _page.GotoAsync("/register");
    }

    public async Task VulNaamInAsync(string voornaam, string achternaam)
    {
        await VoornaamVeld.FillAsync(voornaam);
        await AchternaamVeld.FillAsync(achternaam);
    }

    public async Task ControleerAutomatischIngevuldEmailadresAsync(string emailadres)
    {
        await Assertions.Expect(EmailVeld).ToHaveValueAsync(emailadres);
    }

    public async Task MaakAccountAanAsync()
    {
        await AccountAanmakenKnop.ClickAsync();
    }

    public async Task ControleerAangemaakteAccountgegevensAsync(string gebruikersnaam, string wachtwoord)
    {
        await Assertions.Expect(Bevestigingsdialoog).ToBeVisibleAsync();
        await Assertions.Expect(GebruikersnaamVeld).ToHaveValueAsync(gebruikersnaam);
        await Assertions.Expect(WachtwoordVeld).ToHaveValueAsync(wachtwoord);
    }

    public async Task BevestigRegistratieAsync()
    {
        await BevestigKnop.ClickAsync();
    }

    public async Task ControleerTerugOpLoginpaginaAsync()
    {
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex(".*/login$"));
        await Assertions.Expect(_page.GetByRole(AriaRole.Heading, new() { Name = "Welkom terug" }))
            .ToBeVisibleAsync();
    }
}
