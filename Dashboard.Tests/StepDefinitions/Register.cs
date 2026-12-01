using System.Text.Json;
using Dashboard.Tests.Pages;
using Microsoft.Playwright;
using Reqnroll;

namespace Dashboard.Tests.StepDefinitions;

[Binding]
public class RegisterSteps
{
    private readonly string _gebruikersnaam = $"nieuwe.client.{Guid.NewGuid():N}";
    private const string Wachtwoord = "Tijdelijk123!";
    private readonly IPage _page;
    private readonly RegisterPage _registerPage;

    public RegisterSteps(IPage page, RegisterPage registerPage)
    {
        _page = page;
        _registerPage = registerPage;
    }

    [Given(@"ik ben op de registratiepagina")]
    public async Task GivenIkBenOpDeRegistratiepagina()
    {
        //Uses Playwright's IPage.RouteAsync method to intercept any outgoing HTTP network requests 
        await _page.RouteAsync("**/api/register", async route =>
            await route.FulfillAsync(new()
            {
                Status = 201,
                ContentType = "application/json",
                Body = JsonSerializer.Serialize(new
                {
                    username = _gebruikersnaam,
                    password = Wachtwoord
                })
            }));

        await _registerPage.NavigeerNaarRegistratiePaginaAsync();
    }

    [When(@"ik mijn voor- en achternaam invul")]
    public async Task WhenIkMijnVoorEnAchternaamInvul()
    {
        await _registerPage.VulNaamInAsync("Nieuwe", "Client");
    }

    [Then(@"wordt mijn e-mailadres automatisch ingevuld")]
    public async Task ThenWordtMijnEmailadresAutomatischIngevuld()
    {
        await _registerPage.ControleerAutomatischIngevuldEmailadresAsync("nieuwe.client@dashboard.nl");
    }

    [When(@"ik het account aanmaak")]
    public async Task WhenIkHetAccountAanmaken()
    {
        await _registerPage.MaakAccountAanAsync();
    }

    [Then(@"zie ik een bevestiging met mijn gebruikersnaam en wachtwoord")]
    public async Task ThenZieIkEenBevestigingMetMijnGebruikersnaamEnWachtwoord()
    {
        await _registerPage.ControleerAangemaakteAccountgegevensAsync(_gebruikersnaam, Wachtwoord);
    }

    [When(@"ik de registratie bevestig")]
    public async Task WhenIkDeRegistratieBevestig()
    {
        await _registerPage.BevestigRegistratieAsync();
    }

    [Then(@"keer ik terug naar de loginpagina")]
    public async Task ThenKeerIkTerugNaarDeLoginpagina()
    {
        await _registerPage.ControleerTerugOpLoginpaginaAsync();
    }
}
