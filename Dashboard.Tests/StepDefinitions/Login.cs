using System.Threading.Tasks;
using JouwProject.Pages;
using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Reqnroll; // Vervang door 'using TechTalk.SpecFlow;' indien nodig

namespace JouwProject.StepDefinitions
{
    [Binding]
    public class LoginSteps
    {
        private readonly LoginPage _loginPage;
        private string _geldigeGebruikersnaam = string.Empty;
        private string _geldigWachtwoord = string.Empty;
        private string _eersteFoutmelding = string.Empty;

        public LoginSteps(IPage page)
        {
            _loginPage = new LoginPage(page);
        }

        // --- ACHTERGROND ---

        [Given(@"ik ben op de loginpagina")]
        public async Task GivenIkBenOpDeLoginpagina()
        {
            await _loginPage.NavigeerNaarLoginPaginaAsync();
        }

        // --- GIVEN STAPPEN ---

        [Given(@"ik beschik over geldige cliëntgegevens")]
        public void GivenIkBeschikOverGeldigeClientgegevens()
        {
            _geldigeGebruikersnaam = Environment.GetEnvironmentVariable("CLIENT_USERNAME")
                ?? throw new InvalidOperationException("CLIENT_USERNAME ontbreekt in het .env bestand.");

            _geldigWachtwoord = Environment.GetEnvironmentVariable("CLIENT_PASSWORD")
                ?? throw new InvalidOperationException("CLIENT_PASSWORD ontbreekt in het .env bestand.");
        }

        [Given(@"ik heb de foutmelding gezien na een poging met een bestaande gebruikersnaam en verkeerd wachtwoord")]
        public async Task GivenIkHebDeFoutmeldingGezienNaEenPogingMetEenBestaandeGebruikersnaamEnVerkeerdWachtwoord()
        {
            GivenIkBeschikOverGeldigeClientgegevens();
            await WhenIkMetEenVerkeerdWachtwoordProbeerInTeLoggen();
            await ThenZieIkEenGeneriekeFoutmelding();

            _eersteFoutmelding = await _loginPage.HaalGeneriekeFoutmeldingTekstOpAsync();
        }

        // --- WHEN STAPPEN ---

        [When(@"ik inlog met mijn gebruikersnaam en wachtwoord")]
        public async Task WhenIkInlogMetMijnGebruikersnaamEnWachtwoord()
        {
            await _loginPage.LoginAsync(_geldigeGebruikersnaam, _geldigWachtwoord);
        }

        [When(@"ik een wachtwoord invul")]
        public async Task WhenIkEenWachtwoordInvul()
        {
            await _loginPage.VulWachtwoordInAsync("TestWachtwoord123");
        }

        [When(@"ik met een verkeerd wachtwoord probeer in te loggen")]
        public async Task WhenIkMetEenVerkeerdWachtwoordProbeerInTeLoggen()
        {
            await _loginPage.LoginAsync(_geldigeGebruikersnaam, "FoutiefWachtwoord!999");
        }

        [When(@"ik daarna met een onbekende gebruikersnaam probeer in te loggen")]
        public async Task WhenIkDaarnaMetEenOnbekendeGebruikersnaamProbeerInTeLoggen()
        {
            await _loginPage.LoginAsync("onbekende.gebruiker@voorbeeld.nl", "WillekeurigWachtwoord123");
        }

        [When(@"ik het formulier leeg verstuur")]
        public async Task WhenIkHetFormulierLeegVerstuur()
        {
            await _loginPage.VerstuurFormulierAsync();
        }

        // --- THEN STAPPEN ---

        [Then(@"word ik ingelogd en ga ik naar het dashboard")]
        public async Task ThenWordIkIngelogdEnGaIkNaarHetDashboard()
        {
            await _loginPage.ControleerDoorgestuurdNaarDashboardAsync();
        }

        [Then(@"wordt het wachtwoord gemaskeerd weergegeven")]
        public async Task ThenWordtHetWachtwoordGemaskeerdWeergegeven()
        {
            await _loginPage.ControleerWachtwoordIsGemaskeerdAsync();
        }

        [Then(@"zie ik een generieke foutmelding")]
        public async Task ThenZieIkEenGeneriekeFoutmelding()
        {
            await _loginPage.ControleerGeneriekeFoutmeldingZichtbaarAsync();
        }

        [Then(@"is de foutmelding hetzelfde")]
        public async Task ThenIsDeFoutmeldingHetzelfde()
        {
            await _loginPage.ControleerGeneriekeFoutmeldingZichtbaarAsync();
            var tweedeFoutmelding = await _loginPage.HaalGeneriekeFoutmeldingTekstOpAsync();

            Assert.AreEqual(_eersteFoutmelding, tweedeFoutmelding,
                "De foutmelding bij een onbekende gebruikersnaam wijkt af van een verkeerd wachtwoord.");
        }

        [Then(@"wordt aangegeven dat de gebruikersnaam verplicht is")]
        public async Task ThenWordtAangegevenDatDeGebruikersnaamVerplichtIs()
        {
            await _loginPage.ControleerGebruikersnaamVerplichtMeldingZichtbaarAsync();
        }

        [Then(@"blijf ik uitgelogd")]
        public async Task ThenBlijfIkUitgelogd()
        {
            await _loginPage.ControleerNogOpLoginPaginaAsync();
        }
    }
}
