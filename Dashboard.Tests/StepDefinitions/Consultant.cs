using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Playwright;
using Reqnroll;
using Dashboard.Tests.Pages;

namespace Dashboard.Tests.StepDefinitions;

[Binding]
public sealed class ConsultantSteps
{
    private static readonly string[] Weekdays = ["Zo", "Ma", "Di", "Wo", "Do", "Vr", "Za"];
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IPage _page;
    private readonly DashboardPage _dashboardPage;
    private readonly SettingsPage _settingsPage;
    private ConsultantScenario? _scenario;

    public ConsultantSteps(IPage page, DashboardPage dashboardPage, SettingsPage settingsPage)
    {
        _page = page;
        _dashboardPage = dashboardPage;
        _settingsPage = settingsPage;
    }

    [Given(@"ik ben ingelogd als consultant")]
    public async Task GivenIkBenIngelogdAlsConsultant()
    {
        var username = Environment.GetEnvironmentVariable("E2E_CONSULTANT_USERNAME");
        var password = Environment.GetEnvironmentVariable("E2E_CONSULTANT_PASSWORD");
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            Assert.Inconclusive(
                "Stel E2E_CONSULTANT_USERNAME en E2E_CONSULTANT_PASSWORD in om deze tests uit te voeren.");
        }

        _scenario = new ConsultantScenario();

        await _page.GotoAsync("/login");
        await _page.Locator("#username").FillAsync(username);
        await _page.Locator("#password").FillAsync(password);
        await _page.GetByRole(AriaRole.Button, new() { Name = "Inloggen" }).ClickAsync();
        await _dashboardPage.ExpectConsultantDashboardLoadedAsync();
    }

    [Then(@"zie ik mijn volledige naam, gebruikersnaam en locatie")]
    public async Task ThenZieIkMijnVolledigeNaamGebruikersnaamEnLocatie()
    {
        var response = await GetAsync("/api/consultant");
        Assert.IsTrue(response.Ok, $"Consultantgegevens ophalen mislukt: {await response.TextAsync()}");
        var consultant = await ReadJsonAsync<ConsultantSummary>(response);

        Assert.IsFalse(string.IsNullOrWhiteSpace(consultant.Name));
        Assert.AreNotEqual("Agenda", consultant.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(consultant.Username));
        Assert.IsFalse(string.IsNullOrWhiteSpace(consultant.LocationName));
        await _dashboardPage.ExpectConsultantIdentityAsync(
            consultant.Name,
            consultant.Username,
            consultant.LocationName);
    }

    [When(@"ik de instellingen open en de werkdagen controleer")]
    public async Task WhenIkDeInstellingenOpenEnDeWerkdagenControleer()
    {
        await _dashboardPage.OpenSettingsAsync();
        await Assertions.Expect(_page.Locator("#settings-title")).ToHaveTextAsync("Instellingen");
        var response = await GetAsync("/api/consultant/settings");
        Assert.IsTrue(response.Ok, $"Consultantinstellingen ophalen mislukt: {await response.TextAsync()}");
        var consultant = await ReadJsonAsync<ConsultantSettings>(response);
        Assert.IsFalse(string.IsNullOrWhiteSpace(consultant.Username));
        Assert.AreEqual("********", consultant.Password);
        await Assertions.Expect(_page.Locator("#consultant-name"))
            .ToContainTextAsync($"({consultant.Username})");

        foreach (var weekday in Weekdays.Skip(1).Take(5))
        {
            var isWorkday = consultant.Workdays?.Contains(weekday, StringComparison.OrdinalIgnoreCase) == true;
            await Assertions.Expect(_page.Locator($"[data-weekday=\"{weekday}\"]"))
                .ToBeCheckedAsync(new() { Checked = isWorkday });
        }

        GetScenario().MondayWasEnabled = consultant.Workdays?.Contains("Ma", StringComparison.OrdinalIgnoreCase) == true;
    }

    [When(@"ik maandag uitschakel en de instellingen opsla")]
    public async Task WhenIkMaandagUitschakelEnDeInstellingenOpsla()
    {
        var scenario = GetScenario();
        var mondayWasEnabled = scenario.MondayWasEnabled
            ?? throw new InvalidOperationException("De oorspronkelijke instelling van maandag ontbreekt.");
        var monday = _page.Locator("[data-weekday=\"Ma\"]");

        try
        {
            await monday.UncheckAsync();
            var saveResponseTask = WaitForSettingsSaveAsync();
            await _page.Locator("#save-button").ClickAsync();
            var saveResponse = await saveResponseTask;
            Assert.IsTrue(saveResponse.Ok, $"Instellingen opslaan mislukt: {await saveResponse.TextAsync()}");
            await Assertions.Expect(_page.Locator("#settings-status"))
                .ToHaveTextAsync("Instellingen zijn opgeslagen.");

            var response = await GetAsync("/api/consultant/settings");
            Assert.IsTrue(response.Ok, $"Consultantinstellingen ophalen mislukt: {await response.TextAsync()}");
            var updated = await ReadJsonAsync<ConsultantSettings>(response);
            Assert.IsFalse(updated.Workdays?.Contains("Ma", StringComparison.OrdinalIgnoreCase) == true);
            await Assertions.Expect(monday).Not.ToBeCheckedAsync();
        }
        finally
        {
            if (mondayWasEnabled)
                await monday.CheckAsync();
            else
                await monday.UncheckAsync();

            var restoreResponseTask = WaitForSettingsSaveAsync();
            await _page.Locator("#save-button").ClickAsync();
            var restoreResponse = await restoreResponseTask;
            Assert.IsTrue(restoreResponse.Ok, $"Maandag herstellen mislukt: {await restoreResponse.TextAsync()}");
            var restored = await ReadJsonAsync<ConsultantSettings>(restoreResponse);
            Assert.AreEqual(
                mondayWasEnabled,
                restored.Workdays?.Contains("Ma", StringComparison.OrdinalIgnoreCase) == true);
            await Assertions.Expect(_page.Locator("#settings-status"))
                .ToHaveTextAsync("Instellingen zijn opgeslagen.");
        }
    }

    [Then(@"is de wijziging opgeslagen en is maandag hersteld")]
    public async Task ThenIsDeWijzigingOpgeslagenEnIsMaandagHersteld()
    {
        var mondayWasEnabled = GetScenario().MondayWasEnabled
            ?? throw new InvalidOperationException("De oorspronkelijke instelling van maandag ontbreekt.");
        var response = await GetAsync("/api/consultant/settings");
        Assert.IsTrue(response.Ok, $"Consultantinstellingen ophalen mislukt: {await response.TextAsync()}");
        var consultant = await ReadJsonAsync<ConsultantSettings>(response);
        Assert.AreEqual(
            mondayWasEnabled,
            consultant.Workdays?.Contains("Ma", StringComparison.OrdinalIgnoreCase) == true);
        await Assertions.Expect(_page.Locator("[data-weekday=\"Ma\"]"))
            .ToBeCheckedAsync(new() { Checked = mondayWasEnabled });
    }

    [When(@"ik mijn contactgegevens en werktijden wijzig op het formulier")]
    public async Task WhenIkMijnContactgegevensEnWerktijdenWijzigOpHetFormulier()
    {
        await _settingsPage.OpenAsync();
        var response = await GetAsync("/api/consultant/settings");
        Assert.IsTrue(response.Ok, $"Consultantinstellingen ophalen mislukt: {await response.TextAsync()}");
        var consultant = await ReadJsonAsync<ConsultantSettings>(response);
        var original = ToSettingsValues(consultant);
        GetScenario().OriginalSettings = original;

        var updated = original with
        {
            FirstName = $"Test{original.FirstName}",
            Email = $"settings-{Guid.NewGuid():N}@example.invalid",
            Phone = "0612345678",
            StartWorkday = "09:15",
            EndWorkday = "17:15"
        };
        GetScenario().UpdatedSettings = updated;
        await _settingsPage.FillContactAndWorkHoursAsync(
            updated.FirstName,
            updated.Email,
            updated.Phone,
            updated.StartWorkday,
            updated.EndWorkday);
    }

    [When(@"ik klik op Opslaan")]
    public async Task WhenIkKlikOpOpslaan()
    {
        var saveResponseTask = WaitForSettingsSaveAsync();
        await _page.Locator("#save-button").ClickAsync();
        var saveResponse = await saveResponseTask;

        if (GetScenario().RoleChangeAttempted)
        {
            var body = await saveResponse.TextAsync();
            GetScenario().RoleChangeResponseStatus = saveResponse.Status;
            Assert.IsFalse(
                saveResponse.Ok,
                $"Het wijzigen van de functie naar beheerder zou geweigerd moeten worden, maar de PATCH was succesvol: {body}");
            return;
        }

        Assert.IsTrue(saveResponse.Ok, $"Instellingen opslaan mislukt: {await saveResponse.TextAsync()}");
        await Assertions.Expect(_page.Locator("#settings-status"))
            .ToHaveTextAsync("Instellingen zijn opgeslagen.");
    }

    [Then(@"zijn mijn contactgegevens en werktijden gewijzigd in de database")]
    public async Task ThenZijnMijnContactgegevensEnWerktijdenGewijzigdInDeDatabase()
    {
        var updated = GetScenario().UpdatedSettings
            ?? throw new InvalidOperationException("De gewijzigde consultantinstellingen ontbreken.");
        var response = await GetAsync("/api/consultant/settings");
        Assert.IsTrue(response.Ok, $"Consultantinstellingen ophalen mislukt: {await response.TextAsync()}");
        var saved = await ReadJsonAsync<ConsultantSettings>(response);
        Assert.AreEqual(updated.FirstName, saved.FirstName);
        Assert.AreEqual(updated.Email, saved.Email);
        Assert.AreEqual(updated.Phone, saved.Phone ?? "");
        Assert.AreEqual(updated.StartWorkday, saved.StartWorkday[..5]);
        Assert.AreEqual(updated.EndWorkday, saved.EndWorkday[..5]);
    }

    [When(@"ik mijn functie wijzig op het formulier naar beheerder")]
    public async Task WhenIkMijnFunctieWijzigOpHetFormulierNaarBeheerder()
    {
        await _settingsPage.OpenAsync();
        var response = await GetAsync("/api/consultant/settings");
        Assert.IsTrue(response.Ok, $"Consultantinstellingen ophalen mislukt: {await response.TextAsync()}");
        var consultant = await ReadJsonAsync<ConsultantSettings>(response);

        GetScenario().OriginalRole = consultant.Role;
        GetScenario().RoleChangeAttempted = true;
        await _page.Locator("#setting-role").FillAsync("beheerder");
        await Assertions.Expect(_page.Locator("#setting-role")).ToHaveValueAsync("beheerder");
    }

    [Then(@"wordt er een melding getoond dat de functie niet gewijzigd kan worden naar beheerder")]
    public async Task ThenWordtErEenMeldingGetoondDatDeFunctieNietGewijzigdKanWordenNaarBeheerder()
    {
        var alert = _page.GetByRole(AriaRole.Alert);
        await Assertions.Expect(alert).ToBeVisibleAsync();
        await Assertions.Expect(alert).ToHaveTextAsync(
            "Alleen een beheerder kan een consultant de functie Beheerder geven.");
    }

    [Then(@"is mijn functie niet gewijzigd in de database")]
    public async Task ThenIsMijnFunctieNietGewijzigdInDeDatabase()
    {
        var originalRole = GetScenario().OriginalRole
            ?? throw new InvalidOperationException("De oorspronkelijke functie ontbreekt.");
        var response = await GetAsync("/api/consultant/settings");
        Assert.IsTrue(response.Ok, $"Consultantinstellingen ophalen mislukt: {await response.TextAsync()}");
        var saved = await ReadJsonAsync<ConsultantSettings>(response);
        Assert.AreEqual(originalRole, saved.Role);
    }

    [When(@"ik een andere werklocatie selecteer")]
    public async Task WhenIkEenAndereWerklocatieSelecteer()
    {
        await _page.GotoAsync("/settings");
        var settingsResponse = await GetAsync("/api/consultant/settings");
        var locationsResponse = await GetAsync("/api/consultant/settings/locations");
        Assert.IsTrue(settingsResponse.Ok, $"Consultantinstellingen ophalen mislukt: {await settingsResponse.TextAsync()}");
        Assert.IsTrue(locationsResponse.Ok, $"Werklocaties ophalen mislukt: {await locationsResponse.TextAsync()}");
        var consultant = await ReadJsonAsync<ConsultantSettings>(settingsResponse);
        var locations = await ReadJsonAsync<List<WorkLocation>>(locationsResponse);
        var originalLocation = locations.SingleOrDefault(location => location.Id == consultant.DefaultLocation)
            ?? throw new InvalidOperationException("De huidige werklocatie staat niet in de locatieservice.");
        var locationSelect = _page.Locator("#setting-default-location");
        await Assertions.Expect(locationSelect).ToHaveValueAsync(originalLocation.Id.ToString(CultureInfo.InvariantCulture));

        foreach (var selector in new[] { "#setting-adres", "#setting-postcode", "#setting-plaats" })
        {
            var readOnly = await _page.Locator(selector).EvaluateAsync<bool>("element => element.readOnly");
            Assert.IsTrue(readOnly, $"{selector} hoort alleen-lezen te zijn.");
        }

        await Assertions.Expect(_page.Locator("#setting-adres")).ToHaveValueAsync(originalLocation.Address ?? "");
        await Assertions.Expect(_page.Locator("#setting-postcode")).ToHaveValueAsync(originalLocation.Postcode ?? "");
        await Assertions.Expect(_page.Locator("#setting-plaats")).ToHaveValueAsync(originalLocation.Place ?? "");

        var alternativeLocation = locations.FirstOrDefault(location => location.Id != consultant.DefaultLocation);
        if (alternativeLocation is null)
            Assert.Inconclusive("Er zijn minstens twee locaties nodig om de locatiekeuze te testen.");

        var scenario = GetScenario();
        scenario.OriginalLocation = originalLocation;
        scenario.SelectedLocation = alternativeLocation;

        await locationSelect.SelectOptionAsync(alternativeLocation.Id.ToString(CultureInfo.InvariantCulture));
        await Assertions.Expect(_page.Locator("#setting-adres")).ToHaveValueAsync(alternativeLocation.Address ?? "");
        await Assertions.Expect(_page.Locator("#setting-postcode")).ToHaveValueAsync(alternativeLocation.Postcode ?? "");
        await Assertions.Expect(_page.Locator("#setting-plaats")).ToHaveValueAsync(alternativeLocation.Place ?? "");
        await _page.Locator("#save-button").ClickAsync();
        await Assertions.Expect(_page.Locator("#settings-status"))
            .ToHaveTextAsync("Instellingen zijn opgeslagen.");
    }

    [Then(@"worden de bijbehorende adresgegevens getoond en opgeslagen")]
    public async Task ThenWordenDeBijbehorendeAdresgegevensGetoondEnOpgeslagen()
    {
        var location = GetScenario().SelectedLocation
            ?? throw new InvalidOperationException("De alternatieve werklocatie ontbreekt.");
        await Assertions.Expect(_page.Locator("#setting-adres")).ToHaveValueAsync(location.Address ?? "");
        await Assertions.Expect(_page.Locator("#setting-postcode")).ToHaveValueAsync(location.Postcode ?? "");
        await Assertions.Expect(_page.Locator("#setting-plaats")).ToHaveValueAsync(location.Place ?? "");
        var response = await GetAsync("/api/consultant/settings");
        Assert.IsTrue(response.Ok, $"Consultantinstellingen ophalen mislukt: {await response.TextAsync()}");
        var consultant = await ReadJsonAsync<ConsultantSettings>(response);
        Assert.AreEqual(location.Id, consultant.DefaultLocation);
    }

    [Then(@"is de oorspronkelijke werklocatie hersteld")]
    public async Task ThenIsDeOorspronkelijkeWerklocatieHersteld()
    {
        var location = GetScenario().OriginalLocation
            ?? throw new InvalidOperationException("De oorspronkelijke werklocatie ontbreekt.");
        await RestoreLocationAsync(location);
        var response = await GetAsync("/api/consultant/settings");
        Assert.IsTrue(response.Ok, $"Consultantinstellingen ophalen mislukt: {await response.TextAsync()}");
        var consultant = await ReadJsonAsync<ConsultantSettings>(response);
        Assert.AreEqual(location.Id, consultant.DefaultLocation);
    }

    [When(@"ik een afspraak op een werkdag inplan")]
    public async Task WhenIkEenAfspraakOpEenWerkdagInplan()
    {
        var data = await GetAppointmentDataAsync();
        var datePicker = _page.Locator("#appointment-date-picker");
        await datePicker.ClickAsync();
        var daySelector = $"#appointment-date-calendar [data-date=\"{data.DateValue}\"]";
        for (var month = 0; month < 2 && await _page.Locator(daySelector).CountAsync() == 0; month++)
            await _page.Locator("[data-calendar-next]").ClickAsync();

        var workdayButton = _page.Locator(daySelector);
        await Assertions.Expect(workdayButton).ToBeEnabledAsync();
        await workdayButton.ClickAsync();
        var date = DateTime.ParseExact(data.DateValue, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        await Assertions.Expect(_page.Locator("#appointment-date"))
            .ToHaveValueAsync(date.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture));
        await data.ClientSelect.SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await _page.Locator("#appointment-hour").SelectOptionAsync("10");
        await _page.Locator("#appointment-minute").SelectOptionAsync("15");
        await _page.Locator("#appointment-duration").FillAsync("30");
        await _page.Locator("#appointment-notes").FillAsync(data.Notes);

        var createResponseTask = _page.WaitForResponseAsync(response =>
            response.Url.EndsWith("/api/appointments", StringComparison.Ordinal)
            && response.Request.Method == "POST");
        await _page.GetByRole(AriaRole.Button, new() { Name = "Afspraak opslaan" }).ClickAsync();
        var createResponse = await createResponseTask;
        Assert.AreEqual(201, createResponse.Status, $"Afspraak aanmaken mislukt: {await createResponse.TextAsync()}");
        var appointment = await ReadJsonAsync<Appointment>(createResponse);
        GetScenario().Appointment = appointment;
        GetScenario().CreatedAppointmentId = appointment.Id;
        GetScenario().AppointmentData = data;
    }

    [Then(@"is de afspraak met de juiste gegevens aangemaakt")]
    public void ThenIsDeAfspraakMetDeJuisteGegevensAangemaakt()
    {
        var scenario = GetScenario();
        var appointment = scenario.Appointment
            ?? throw new InvalidOperationException("De aangemaakte afspraak ontbreekt.");
        var data = scenario.AppointmentData
            ?? throw new InvalidOperationException("De afspraakgegevens ontbreken.");
        Assert.AreEqual(data.ClientName, appointment.Client);
        Assert.IsFalse(string.IsNullOrWhiteSpace(appointment.ClientUsername));
        Assert.AreEqual(data.DateValue, appointment.Date);
        Assert.AreEqual("10:15", appointment.Start);
        Assert.AreEqual(data.Notes, appointment.Notes);
    }

    [When(@"ik een datum in het verleden invul")]
    public async Task WhenIkEenDatumInHetVerledenInvul()
    {
        await GetAppointmentDataAsync();
        var yesterday = DateTime.Today.AddDays(-1);
        while (yesterday.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            yesterday = yesterday.AddDays(-1);
        await _page.Locator("#appointment-date")
            .FillAsync(yesterday.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture));
        await _page.Locator("#appointment-date").BlurAsync();
    }

    [Then(@"wordt gemeld dat een datum in het verleden niet is toegestaan")]
    public async Task ThenWordtGemeldDatEenDatumInHetVerledenNietIsToegestaan()
    {
        await Assertions.Expect(_page.Locator("#appointment-date-error"))
            .ToHaveTextAsync("Een datum in het verleden is niet toegestaan.");
    }

    [When(@"ik een ongeldige datum invul")]
    public async Task WhenIkEenOngeldigeDatumInvul()
    {
        await GetAppointmentDataAsync();
        await _page.Locator("#appointment-date").FillAsync("48022030");
        await _page.Locator("#appointment-date").BlurAsync();
    }

    [Then(@"wordt gemeld dat de ingevoerde datum ongeldig is")]
    public async Task ThenWordtGemeldDatDeIngevoerdeDatumOngeldigIs()
    {
        await Assertions.Expect(_page.Locator("#appointment-date-error"))
            .ToHaveTextAsync("De ingevoerde datum is ongeldig");
    }

    [When(@"ik een niet-ingeroosterde dag als afspraakdatum probeer te gebruiken")]
    public async Task WhenIkEenNietIngeroosterdeDagAlsAfspraakdatumProbeerTeGebruiken()
    {
        var data = await GetAppointmentDataAsync();
        var unavailableDate = DateTime.Today.AddDays(1);
        var foundUnavailableDay = false;
        for (var day = 0; day < 14; day++)
        {
            if (!IsWorkday(data.Workdays, unavailableDate))
            {
                foundUnavailableDay = true;
                break;
            }

            unavailableDate = unavailableDate.AddDays(1);
        }

        if (!foundUnavailableDay)
            throw new InvalidOperationException("Er is binnen twee weken geen niet-ingeroosterde dag gevonden.");

        var isoDate = unavailableDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var daySelector = $"#appointment-date-calendar [data-date=\"{isoDate}\"]";
        await _page.Locator("#appointment-date-picker").ClickAsync();
        for (var month = 0; month < 2 && await _page.Locator(daySelector).CountAsync() == 0; month++)
            await _page.Locator("[data-calendar-next]").ClickAsync();
        await Assertions.Expect(_page.Locator(daySelector)).ToBeDisabledAsync();

        var response = await PostAsync("/api/appointments", new
        {
            date = isoDate,
            client = data.ClientName,
            start = "10:15",
            durationMinutes = 30,
            notes = ""
        });
        Assert.AreEqual(400, response.Status, $"De API had de niet-werkdag moeten weigeren: {await response.TextAsync()}");
        var error = await ReadJsonAsync<ApiError>(response);
        var expectedError = $"consultant niet aanwezig op {unavailableDate:dd-MM-yyyy}";
        Assert.AreEqual(expectedError, error.Error);

        await _page.Locator("#appointment-date")
            .FillAsync(unavailableDate.ToString("ddMMyyyy", CultureInfo.InvariantCulture));
        await _page.Locator("#appointment-date").BlurAsync();
        await Assertions.Expect(_page.Locator("#appointment-date-error")).ToHaveTextAsync(error.Error);
    }

    [Then(@"is die dag niet beschikbaar en wordt de afspraak geweigerd")]
    public async Task ThenIsDieDagNietBeschikbaarEnWordtDeAfspraakGeweigerd()
    {
        await Assertions.Expect(_page.Locator("#appointment-date-error"))
            .ToContainTextAsync("consultant niet aanwezig op");
    }

    [When(@"ik via de API een afspraak in het verleden probeer te maken")]
    public async Task WhenIkViaDeApiEenAfspraakInHetVerledenProbeerTeMaken()
    {
        var data = await GetAppointmentDataAsync();
        var pastDate = DateTime.Today.AddDays(-1);
        while (pastDate.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            pastDate = pastDate.AddDays(-1);
        var response = await PostAsync("/api/appointments", new
        {
            date = pastDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            client = data.ClientName,
            start = "10:15",
            durationMinutes = 30,
            notes = ""
        });
        GetScenario().ApiResponse = new ApiResult(response.Status, await ReadJsonAsync<JsonElement>(response));
    }

    [Then(@"wordt de afspraak geweigerd met een foutmelding")]
    public void ThenWordtDeAfspraakGeweigerdMetEenFoutmelding()
    {
        var result = GetScenario().ApiResponse
            ?? throw new InvalidOperationException("Het API-resultaat ontbreekt.");
        Assert.AreEqual(400, result.Status);
        Assert.AreEqual("Afspraken in het verleden zijn niet toegestaan.", result.Body.GetProperty("error").GetString());
    }

    [When(@"ik een afspraak aanmaak via de API")]
    public async Task WhenIkEenAfspraakAanmaakViaDeApi()
    {
        var data = await GetAppointmentDataAsync();
        var response = await PostAsync("/api/appointments", new
        {
            date = data.DateValue,
            client = data.ClientName,
            start = "10:15",
            durationMinutes = 30,
            notes = data.Notes
        });
        Assert.AreEqual(201, response.Status, $"Afspraak via de API aanmaken mislukt: {await response.TextAsync()}");
        var appointment = await ReadJsonAsync<Appointment>(response);
        var scenario = GetScenario();
        scenario.Appointment = appointment;
        scenario.CreatedAppointmentId = appointment.Id;
        scenario.AppointmentData = data;
    }

    [Then(@"wordt de afspraak zichtbaar in de agenda")]
    public async Task ThenWordtDeAfspraakZichtbaarInDeAgenda()
    {
        var scenario = GetScenario();
        var appointment = scenario.Appointment
            ?? throw new InvalidOperationException("De aangemaakte afspraak ontbreekt.");
        var data = scenario.AppointmentData
            ?? throw new InvalidOperationException("De afspraakgegevens ontbreken.");
        await _page.ReloadAsync();

        var clientOption = _page.Locator("#agenda-client-filter option")
            .Filter(new() { HasText = data.ClientName });
        await Assertions.Expect(clientOption).ToHaveCountAsync(1);
        await Assertions.Expect(clientOption).ToHaveTextAsync(data.ClientName);
        var appointmentDate = DateTime.ParseExact(data.DateValue, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (MondayOf(appointmentDate) > MondayOf(DateTime.Today))
            await _page.Locator("#next-week").ClickAsync();

        var card = _page.Locator(".appointment-card").Filter(new() { HasText = data.Notes });
        await Assertions.Expect(card).ToHaveCountAsync(1);
        await Assertions.Expect(card).ToContainTextAsync(data.ClientName);
        await Assertions.Expect(card).ToContainTextAsync("10:15 - 10:45");
        await Assertions.Expect(card).ToContainTextAsync(data.Notes);
    }

    [AfterScenario]
    public async Task AfterScenario()
    {
        if (_scenario?.OriginalSettings is not null && _scenario.UpdatedSettings is not null)
        {
            await _settingsPage.OpenAsync();
            await SaveSettingsAsync(_scenario.OriginalSettings);
        }

        if (_scenario?.OriginalLocation is not null)
            await RestoreLocationAsync(_scenario.OriginalLocation);

        if (!string.IsNullOrWhiteSpace(_scenario?.CreatedAppointmentId))
        {
            var response = await _page.APIRequest.DeleteAsync(
                UrlFor($"/api/appointments/{Uri.EscapeDataString(_scenario.CreatedAppointmentId)}"));
            Assert.AreEqual(204, response.Status, $"Afspraak opruimen mislukt: {await response.TextAsync()}");
        }
    }

    private async Task<AppointmentData> GetAppointmentDataAsync()
    {
        var clientSelect = _page.Locator("#appointment-client");
        await Assertions.Expect(clientSelect).ToBeEnabledAsync();
        var clientOption = clientSelect.Locator("option").Nth(1);
        await Assertions.Expect(clientOption).ToBeAttachedAsync();
        var clientName = (await clientOption.TextContentAsync())?.Trim();
        if (string.IsNullOrWhiteSpace(clientName))
            throw new InvalidOperationException("Er is geen cliënt beschikbaar voor de afspraaktest.");

        var response = await GetAsync("/api/consultant");
        Assert.IsTrue(response.Ok, $"Consultantgegevens ophalen mislukt: {await response.TextAsync()}");
        var consultant = await ReadJsonAsync<ConsultantSettings>(response);
        var workdays = consultant.Workdays ?? "";
        if (string.IsNullOrWhiteSpace(workdays))
            throw new InvalidOperationException("Voor deze consultant zijn geen werkdagen ingesteld.");

        var data = new AppointmentData(
            clientSelect,
            clientName,
            GetNextWeekday(workdays).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            $"Consultant appointment {Guid.NewGuid():N}",
            workdays);
        GetScenario().AppointmentData = data;
        return data;
    }

    private async Task SaveSettingsAsync(SettingsValues values)
    {
        await _page.Locator("#setting-first-name").FillAsync(values.FirstName);
        await _page.Locator("#setting-prefix").FillAsync(values.Prefix);
        await _page.Locator("#setting-last-name").FillAsync(values.LastName);
        await _page.Locator("#setting-email").FillAsync(values.Email);
        await _page.Locator("#setting-phone").FillAsync(values.Phone);
        await _page.Locator("#setting-role").FillAsync(values.Role);
        await _page.Locator("#setting-start-werkdag").FillAsync(values.StartWorkday);
        await _page.Locator("#setting-einde-werkdag").FillAsync(values.EndWorkday);
        await _page.Locator("#setting-default-location")
            .SelectOptionAsync(values.DefaultLocation.ToString(CultureInfo.InvariantCulture));

        foreach (var weekday in Weekdays.Skip(1).Take(5))
        {
            var checkbox = _page.Locator($"[data-weekday=\"{weekday}\"]");
            if (values.Workdays.Contains(weekday, StringComparer.OrdinalIgnoreCase))
                await checkbox.CheckAsync();
            else
                await checkbox.UncheckAsync();
        }

        var saveResponseTask = WaitForSettingsSaveAsync();
        await _page.Locator("#save-button").ClickAsync();
        var saveResponse = await saveResponseTask;
        Assert.IsTrue(saveResponse.Ok, $"Instellingen opslaan mislukt: {await saveResponse.TextAsync()}");
        await Assertions.Expect(_page.Locator("#settings-status"))
            .ToHaveTextAsync("Instellingen zijn opgeslagen.");
    }

    private async Task RestoreLocationAsync(WorkLocation originalLocation)
    {
        var response = await GetAsync("/api/consultant/settings");
        Assert.IsTrue(response.Ok, $"Consultantinstellingen ophalen mislukt: {await response.TextAsync()}");
        var consultant = await ReadJsonAsync<ConsultantSettings>(response);
        if (consultant.DefaultLocation == originalLocation.Id)
            return;

        await _page.GotoAsync("/settings");
        await _page.Locator("#setting-default-location")
            .SelectOptionAsync(originalLocation.Id.ToString(CultureInfo.InvariantCulture));
        await _page.Locator("#save-button").ClickAsync();
        await Assertions.Expect(_page.Locator("#settings-status"))
            .ToHaveTextAsync("Instellingen zijn opgeslagen.");
    }

    private Task<IResponse> WaitForSettingsSaveAsync() =>
        _page.WaitForResponseAsync(response =>
            response.Url == UrlFor("/api/consultant/settings")
            && response.Request.Method == "PATCH");

    private Task<IAPIResponse> GetAsync(string path) => _page.APIRequest.GetAsync(UrlFor(path));

    private Task<IAPIResponse> PostAsync(string path, object data) =>
        _page.APIRequest.PostAsync(UrlFor(path), new() { DataObject = data });

    private Task<IAPIResponse> PatchAsync(string path, object data) =>
        _page.APIRequest.PatchAsync(UrlFor(path), new() { DataObject = data });

    private string UrlFor(string path) => new Uri(new Uri(_page.Url), path).ToString();

    private static async Task<T> ReadJsonAsync<T>(IAPIResponse response)
    {
        var json = await response.TextAsync();
        return ParseJson<T>(json);
    }

    private static async Task<T> ReadJsonAsync<T>(IResponse response)
    {
        var json = await response.TextAsync();
        return ParseJson<T>(json);
    }

    private static T ParseJson<T>(string json)
    {
        return JsonSerializer.Deserialize<T>(json, JsonOptions)
            ?? throw new InvalidOperationException($"De API gaf een lege of ongeldige JSON-respons: {json}");
    }

    private ConsultantScenario GetScenario() =>
        _scenario ?? throw new InvalidOperationException("De consultantcontext is niet geïnitialiseerd.");

    private static SettingsValues ToSettingsValues(ConsultantSettings settings) => new(
        settings.FirstName,
        settings.Prefix ?? "",
        settings.LastName,
        settings.Email,
        settings.Phone ?? "",
        settings.Role,
        settings.StartWorkday[..5],
        settings.EndWorkday[..5],
        settings.DefaultLocation,
        Weekdays.Skip(1).Take(5)
            .Where(day => settings.Workdays?.Contains(day, StringComparison.OrdinalIgnoreCase) == true)
            .ToArray());

    private static DateTime GetNextWeekday(string workdays)
    {
        var date = DateTime.Today.AddDays(1);
        for (var day = 0; day < 14; day++, date = date.AddDays(1))
        {
            if (IsWorkday(workdays, date))
                return date;
        }

        throw new InvalidOperationException("Er is binnen twee weken geen werkdag voor deze consultant gevonden.");
    }

    private static bool IsWorkday(string workdays, DateTime date) =>
        workdays.Contains(Weekdays[(int)date.DayOfWeek], StringComparison.OrdinalIgnoreCase);

    private static DateTime MondayOf(DateTime date) =>
        date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    private sealed class ConsultantScenario
    {
        public bool? MondayWasEnabled { get; set; }
        public SettingsValues? OriginalSettings { get; set; }
        public SettingsValues? UpdatedSettings { get; set; }
        public string? OriginalRole { get; set; }
        public bool RoleChangeAttempted { get; set; }
        public int? RoleChangeResponseStatus { get; set; }
        public WorkLocation? OriginalLocation { get; set; }
        public WorkLocation? SelectedLocation { get; set; }
        public AppointmentData? AppointmentData { get; set; }
        public Appointment? Appointment { get; set; }
        public string? CreatedAppointmentId { get; set; }
        public ApiResult? ApiResponse { get; set; }
    }

    private sealed record SettingsValues(
        [property: JsonPropertyName("voornaam")] string FirstName,
        [property: JsonPropertyName("tussenvoegsel")] string Prefix,
        [property: JsonPropertyName("achternaam")] string LastName,
        [property: JsonPropertyName("email")] string Email,
        [property: JsonPropertyName("telefoonnummer")] string Phone,
        [property: JsonPropertyName("functie")] string Role,
        [property: JsonPropertyName("start_werkdag")] string StartWorkday,
        [property: JsonPropertyName("einde_werkdag")] string EndWorkday,
        [property: JsonPropertyName("defaultlocatie")] int DefaultLocation,
        [property: JsonPropertyName("werkdagen")] string[] Workdays);

    private sealed record AppointmentData(
        ILocator ClientSelect,
        string ClientName,
        string DateValue,
        string Notes,
        string Workdays);

    private sealed class ConsultantSummary
    {
        [JsonPropertyName("name")] public string Name { get; init; } = "";
        [JsonPropertyName("username")] public string Username { get; init; } = "";
        [JsonPropertyName("locationName")] public string LocationName { get; init; } = "";
    }

    private sealed class ConsultantSettings
    {
        [JsonPropertyName("username")] public string Username { get; init; } = "";
        [JsonPropertyName("password")] public string Password { get; init; } = "";
        [JsonPropertyName("werkdagen")] public string? Workdays { get; init; }
        [JsonPropertyName("voornaam")] public string FirstName { get; init; } = "";
        [JsonPropertyName("tussenvoegsel")] public string? Prefix { get; init; }
        [JsonPropertyName("achternaam")] public string LastName { get; init; } = "";
        [JsonPropertyName("email")] public string Email { get; init; } = "";
        [JsonPropertyName("telefoonnummer")] public string? Phone { get; init; }
        [JsonPropertyName("functie")] public string Role { get; init; } = "";
        [JsonPropertyName("start_werkdag")] public string StartWorkday { get; init; } = "";
        [JsonPropertyName("einde_werkdag")] public string EndWorkday { get; init; } = "";
        [JsonPropertyName("defaultlocatie")] public int DefaultLocation { get; init; }
    }

    private sealed class WorkLocation
    {
        [JsonPropertyName("id")] public int Id { get; init; }
        [JsonPropertyName("naam")] public string Name { get; init; } = "";
        [JsonPropertyName("adres")] public string? Address { get; init; }
        [JsonPropertyName("postcode")] public string? Postcode { get; init; }
        [JsonPropertyName("plaats")] public string? Place { get; init; }
    }

    private sealed class Appointment
    {
        [JsonPropertyName("id")] public string Id { get; init; } = "";
        [JsonPropertyName("client")] public string Client { get; init; } = "";
        [JsonPropertyName("clientUsername")] public string ClientUsername { get; init; } = "";
        [JsonPropertyName("date")] public string Date { get; init; } = "";
        [JsonPropertyName("start")] public string Start { get; init; } = "";
        [JsonPropertyName("notes")] public string Notes { get; init; } = "";
    }

    private sealed class ApiError
    {
        [JsonPropertyName("error")] public string Error { get; init; } = "";
    }

    private sealed record ApiResult(int Status, JsonElement Body);
}
