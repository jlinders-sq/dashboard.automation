using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Dashboard.Tests.Pages;
using Microsoft.Playwright;
using Reqnroll;

namespace Dashboard.Tests.StepDefinitions;

[Binding]
public sealed class BeheerConsultantSteps
{
    private static readonly string[] Weekdays = ["Ma", "Di", "Wo", "Do", "Vr"];
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IPage _page;
    private readonly BeheerConsultantPage _beheerConsultantPage;
    private BeheerConsultantPage.ConsultantDetails? _originalConsultant;
    private BeheerConsultantPage.ConsultantDetails? _updatedConsultant;

    public BeheerConsultantSteps(IPage page, BeheerConsultantPage beheerConsultantPage)
    {
        _page = page;
        _beheerConsultantPage = beheerConsultantPage;
    }

    [Given(@"ik ben ingelogd als beheerder en heb het beheerscherm consultant geopend")]
    public async Task GivenIkBenIngelogdAlsBeheerderEnHebHetBeheerschermConsultantGeopend()
    {
        var username = Environment.GetEnvironmentVariable("E2E_BEHEERDER_USERNAME");
        var password = Environment.GetEnvironmentVariable("E2E_BEHEERDER_PASSWORD");
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            Assert.Inconclusive(
                "Stel E2E_BEHEERDER_USERNAME en E2E_BEHEERDER_PASSWORD in om deze tests uit te voeren.");
            return;
        }

        await _page.GotoAsync("/login");
        await _page.Locator("#username").FillAsync(username);
        await _page.Locator("#password").FillAsync(password);
        await _page.GetByRole(AriaRole.Button, new() { Name = "Inloggen" }).ClickAsync();
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex(@"/dashboard$"));
        await _beheerConsultantPage.OpenAsync();
    }

    [When(@"ik een consultant selecteer")]
    public async Task WhenIkEenConsultantSelecteer()
    {
        var username = Environment.GetEnvironmentVariable("E2E_CONSULTANT_USERNAME");
        if (string.IsNullOrWhiteSpace(username))
            throw new InvalidOperationException("E2E_CONSULTANT_USERNAME ontbreekt.");
        username = username.Trim();

        await _beheerConsultantPage.SelectConsultantAsync(username);
        _originalConsultant = await _beheerConsultantPage.ReadSelectedConsultantAsync();
    }

    [Then(@"zie ik de volledige naam, gebruikersnaam, werkdagen en locatie van de consultant")]
    public async Task ThenZieIkDeVolledigeNaamGebruikersnaamWerkdagenEnLocatieVanDeConsultant()
    {
        var consultant = GetOriginalConsultant();
        var location = await GetLocationAsync(consultant.DefaultLocation);

        await _beheerConsultantPage.ExpectConsultantDetailsAsync(
            consultant.FirstName,
            consultant.Prefix ?? "",
            consultant.LastName,
            consultant.Username,
            consultant.Workdays ?? "",
            consultant.DefaultLocation,
            location.Name);
    }

    [When(@"ik de contactgegevens en werkdagen van de consultant wijzig")]
    public async Task WhenIkDeContactgegevensEnWerkdagenVanDeConsultantWijzig()
    {
        var original = GetOriginalConsultant();
        var updatedWorkdays = ToggleMonday(original.Workdays);
        _updatedConsultant = original with
        {
            FirstName = original.FirstName == "E2E Test" ? "Test E2E" : "E2E Test",
            Email = $"beheer-{Guid.NewGuid():N}@example.invalid",
            Phone = "0612345678",
            StartWorkday = "09:15",
            EndWorkday = "17:15",
            Workdays = updatedWorkdays
        };

        await _beheerConsultantPage.FillContactAndWorkHoursAsync(
            _updatedConsultant.FirstName,
            _updatedConsultant.Email,
            _updatedConsultant.Phone ?? "",
            _updatedConsultant.StartWorkday[..5],
            _updatedConsultant.EndWorkday[..5]);
        await _beheerConsultantPage.SetWorkdaysAsync(_updatedConsultant.Workdays ?? "");
    }

    [When(@"ik wijzig de functie van de consultant naar ""(.*)""")]
    public async Task WhenIkDeFunctieVanDeConsultantWijzigNaar(string function)
    {
        var original = GetOriginalConsultant();
        if (string.IsNullOrWhiteSpace(function))
            throw new ArgumentException("De gewenste functie mag niet leeg zijn.", nameof(function));

        var updatedFunction = function.Trim();
        _updatedConsultant = original with { Function = updatedFunction };
        await _beheerConsultantPage.SetFunctionAsync(updatedFunction);
    }

    [When(@"ik wijzig de locatie van de consultant")]
    public async Task WhenIkDeLocatieVanDeConsultantWijzig()
    {
        var original = GetOriginalConsultant();
        var alternativeLocations = (await GetLocationsAsync())
        .Where(location => location.Id != original.DefaultLocation)
        .ToList();
        if (alternativeLocations.Count == 0)
            Assert.Inconclusive("Er zijn minstens twee werklocaties nodig om de locatie te wijzigen.");

        var alternativeLocation = alternativeLocations[Random.Shared.Next(alternativeLocations.Count)];
        _updatedConsultant = original with { DefaultLocation = alternativeLocation.Id };
        await _beheerConsultantPage.SetLocationAsync(alternativeLocation.Id);
    }

    [When(@"ik sla de consultantgegevens op")]
    public async Task WhenIkDeConsultantgegevensOpsla()
    {
        var response = await _beheerConsultantPage.SaveAsync(GetOriginalConsultant().Username);
        Assert.IsTrue(response.Ok, $"Consultantgegevens opslaan mislukt: {await response.TextAsync()}");
        await _beheerConsultantPage.ExpectSavedAsync();
    }

    [Then(@"zijn de consultantgegevens gewijzigd in de database")]
    public async Task ThenZijnDeConsultantgegevensGewijzigdInDeDatabase()
    {
        var updated = _updatedConsultant
            ?? throw new InvalidOperationException("De bijgewerkte consultantgegevens ontbreken.");
        var saved = await _beheerConsultantPage.ReadSelectedConsultantAsync();

        Assert.AreEqual(updated.FirstName, saved.FirstName);
        Assert.AreEqual(updated.Email, saved.Email);
        Assert.AreEqual(updated.Phone ?? "", saved.Phone ?? "");
        Assert.AreEqual(updated.StartWorkday[..5], saved.StartWorkday[..5]);
        Assert.AreEqual(updated.EndWorkday[..5], saved.EndWorkday[..5]);
        Assert.AreEqual(NormalizeWorkdays(updated.Workdays), NormalizeWorkdays(saved.Workdays));
    }

    [Then(@"is de functie van de consultant gewijzigd in de database")]
    public async Task ThenIsDeFunctieVanDeConsultantGewijzigdInDeDatabase()
    {
        var updated = _updatedConsultant
            ?? throw new InvalidOperationException("De bijgewerkte consultantgegevens ontbreken.");
        var saved = await _beheerConsultantPage.ReadSelectedConsultantAsync();

        Assert.AreEqual(updated.Function, saved.Function);
    }

    [Then(@"is de werklocatie van de consultant gewijzigd in de database")]
    public async Task ThenIsDeWerklocatieVanDeConsultantGewijzigdInDeDatabase()
    {
        var updated = _updatedConsultant
            ?? throw new InvalidOperationException("De bijgewerkte consultantgegevens ontbreken.");
        var saved = await _beheerConsultantPage.ReadSelectedConsultantAsync();

        Assert.AreEqual(updated.DefaultLocation, saved.DefaultLocation);
    }

    [AfterScenario]
    public async Task AfterScenario()
    {
        if (_originalConsultant is null || _updatedConsultant is null)
            return;

        await _beheerConsultantPage.FillContactAndWorkHoursAsync(
            _originalConsultant.FirstName,
            _originalConsultant.Email,
            _originalConsultant.Phone ?? "",
            _originalConsultant.StartWorkday[..5],
            _originalConsultant.EndWorkday[..5],
            _originalConsultant.Function);
        await _beheerConsultantPage.SetLocationAsync(_originalConsultant.DefaultLocation);
        await _beheerConsultantPage.SetWorkdaysAsync(_originalConsultant.Workdays ?? "");

        var response = await _beheerConsultantPage.SaveAsync(_originalConsultant.Username);
        Assert.IsTrue(response.Ok, $"Consultantgegevens herstellen mislukt: {await response.TextAsync()}");
    }

    private async Task<ManagedLocation> GetLocationAsync(int locationId)
    {
        var locations = await GetLocationsAsync();
        return locations.SingleOrDefault(location => location.Id == locationId)
            ?? throw new InvalidOperationException($"Werklocatie '{locationId}' ontbreekt in de locaties-API.");
    }

    private async Task<ManagedLocation[]> GetLocationsAsync()
    {
        var response = await _page.APIRequest.GetAsync(UrlFor("/api/consultant/settings/locations"));
        Assert.IsTrue(response.Ok, $"Locaties ophalen mislukt: {await response.TextAsync()}");
        return JsonSerializer.Deserialize<ManagedLocation[]>(
            await response.TextAsync(),
            JsonOptions) ?? throw new InvalidOperationException("De locaties-API gaf geen geldige JSON.");
    }

    private string UrlFor(string path) => new Uri(new Uri(_page.Url), path).ToString();

    private BeheerConsultantPage.ConsultantDetails GetOriginalConsultant() =>
        _originalConsultant
        ?? throw new InvalidOperationException("De oorspronkelijke consultantgegevens ontbreken.");

    private static string ToggleMonday(string? workdays)
    {
        var selected = Weekdays
            .Where(day => workdays?.Contains(day, StringComparison.OrdinalIgnoreCase) == true)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!selected.Add("Ma"))
            selected.Remove("Ma");

        return string.Concat(Weekdays.Where(selected.Contains));
    }

    private static string NormalizeWorkdays(string? workdays) =>
        string.Concat(Weekdays.Where(day =>
            workdays?.Contains(day, StringComparison.OrdinalIgnoreCase) == true));

    private sealed record ManagedLocation(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("naam")] string Name);
}
