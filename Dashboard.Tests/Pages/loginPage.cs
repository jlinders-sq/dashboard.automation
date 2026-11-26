using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Text.Json;
using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace JouwProject.Pages
{
    public class LoginPage
    {
        private readonly IPage _page;
        private const string LoginUrl = "https://demo-clientagenda.onrender.com/";

        public LoginPage(IPage page)
        {
            _page = page;
        }

        // --- LOCATORS (Pas deze aan op jouw HTML/DOM) ---
        private ILocator GebruikersnaamVeld => _page.Locator("#username");
        private ILocator WachtwoordVeld => _page.Locator("#password");
        private ILocator InlogKnop => _page.GetByRole(AriaRole.Button, new() { Name = "Inloggen" });
        private ILocator GeneriekeFoutmelding => _page.Locator("#login-error");
        private ILocator GebruikersnaamValidatieMelding => _page.Locator("#username-error");

        // --- ACTIES ---

        public async Task NavigeerNaarLoginPaginaAsync()
        {
            await _page.GotoAsync(LoginUrl);
        }

        public async Task VulWachtwoordInAsync(string wachtwoord)
        {
            await WachtwoordVeld.FillAsync(wachtwoord);
        }

        public async Task VerstuurFormulierAsync()
        {
            await InlogKnop.ClickAsync();
        }

        public async Task LoginAsync(string gebruikersnaam, string wachtwoord)
        {
            await GebruikersnaamVeld.FillAsync(gebruikersnaam);
            await WachtwoordVeld.FillAsync(wachtwoord);
            await InlogKnop.ClickAsync();
        }

        public async Task<string> HaalGeneriekeFoutmeldingTekstOpAsync()
        {
            return (await GeneriekeFoutmelding.InnerTextAsync()).Trim();
        }

        // --- ASSERTIONS / CONTROLES ---

        public async Task ControleerWachtwoordIsGemaskeerdAsync()
        {
            await Assertions.Expect(WachtwoordVeld).ToHaveAttributeAsync("type", "password");
        }

        public async Task ControleerGeneriekeFoutmeldingZichtbaarAsync()
        {
            await Assertions.Expect(GeneriekeFoutmelding).ToBeVisibleAsync();
            await Assertions.Expect(GeneriekeFoutmelding).ToContainTextAsync("Ongeldige gebruikersnaam of wachtwoord");
        }

        public async Task ControleerGebruikersnaamVerplichtMeldingZichtbaarAsync()
        {
            var status = await GebruikersnaamVeld.EvaluateAsync<JsonElement>("""
        el => ({
            required: el.required,
            valid: el.validity.valid,
            validationMessage: el.validationMessage
        })
        """);

            var required = status.GetProperty("required").GetBoolean();
            var valid = status.GetProperty("valid").GetBoolean();
            var validationMessage = status.GetProperty("validationMessage").GetString();

            Assert.IsTrue(required, "Het gebruikersnaamveld zou verplicht moeten zijn.");
            Assert.IsFalse(valid, "Het gebruikersnaamveld zou na het versturen zonder waarde ongeldig moeten zijn.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(validationMessage),
                "De browser zou een validatiemelding voor het lege gebruikersnaamveld moeten tonen.");
        }

        public async Task ControleerNogOpLoginPaginaAsync()
        {
            await Assertions.Expect(_page).ToHaveURLAsync(new Regex(".*/login"));
            await Assertions.Expect(InlogKnop).ToBeVisibleAsync();
        }

        public async Task ControleerDoorgestuurdNaarDashboardAsync()
        {
            await Assertions.Expect(_page).ToHaveURLAsync(new Regex(".*/dashboard"));
        }

    }
}
