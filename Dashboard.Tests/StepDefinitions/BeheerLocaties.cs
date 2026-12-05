using System.Text.Json;
using System.Text.Json.Serialization;
using Dashboard.Tests.Pages;
using Microsoft.Playwright;
using Reqnroll;

namespace Dashboard.Tests.StepDefinitions;

[Binding]
public sealed class BeheerLocatiesSteps
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IPage _page;
    private readonly BeheerLocatiesPage _locatiesPage;
    private BeheerLocatiesPage.LocationDetails? _originalLocation;
    private BeheerLocatiesPage.LocationDetails? _updatedLocation;
    private bool _locationWasSaved;

    public BeheerLocatiesSteps(IPage page, BeheerLocatiesPage locatiesPage)
    {
        _page = page;
        _locatiesPage = locatiesPage;
    }

    [When(@"ik een locatie selecteer")]
    public async Task WhenIkEenLocatieSelecteer()
    {
        await _locatiesPage.OpenAsync();

        var locations = await GetLocationsAsync();
        Assert.IsTrue(locations.Length > 0, "Er is geen locatie beschikbaar om te wijzigen.");

        var location = locations[0];
        _originalLocation = await GetLocationFromApiAsync(location.Id);
        await _locatiesPage.SelectLocationAsync(location.Id);
    }

    [When(@"ik wijzig de adresgegevens van de locatie")]
    public async Task WhenIkDeAdresgegevensVanDeLocatieWijzig()
    {
        var original = GetOriginalLocation();
        _updatedLocation = original with
        {
            Adres = $"E2E Straat {Guid.NewGuid():N}",
            Postcode = "1234 AB",
            Plaats = "E2E Stad",
            Phone = "0612345678"
        };

        await _locatiesPage.FillLocationDetailsAsync(
            _updatedLocation.LocationName,
            _updatedLocation.Adres,
            _updatedLocation.Postcode,
            _updatedLocation.Plaats,
            _updatedLocation.Phone ?? "");
    }

    [When(@"ik sla de locatiegegevens op")]
    public async Task WhenIkDeLocatiegegevensOpsla()
    {
        var updated = GetUpdatedLocation();
        var response = await _locatiesPage.SaveAsync(updated.Id);
        Assert.IsTrue(response.Ok, $"Locatiegegevens opslaan mislukt: {await response.TextAsync()}");
        _locationWasSaved = true;
        await _locatiesPage.ExpectSavedAsync();
    }

    [Then(@"zijn de adresgegevens van de locatie gewijzigd in de database")]
    public async Task ThenZijnDeAdresgegevensVanDeLocatieGewijzigdInDeDatabase()
    {
        var updated = GetUpdatedLocation();
        var saved = await GetLocationFromApiAsync(updated.Id);

        Assert.AreEqual(updated.Adres, saved.Adres);
        Assert.AreEqual(
            NormalizePostcode(updated.Postcode),
            NormalizePostcode(saved.Postcode));
        Assert.AreEqual(updated.Plaats, saved.Plaats);
        Assert.AreEqual(updated.Phone ?? "", saved.Phone ?? "");
    }

    [When(@"ik annuleer het opslaan van de locatiegegevens")]
    public async Task WhenIkAnnuleerHetOpslaanVanDeLocatiegegevens()
    {
        await _locatiesPage.CancelAsync();
    }

    [Then(@"zijn de gegevens van de locatie niet gewijzigd in de database")]
    public async Task ThenZijnDeGegevensVanDeLocatieNietGewijzigdInDeDatabase()
    {
        var original = GetOriginalLocation();
        var saved = await GetLocationFromApiAsync(original.Id);

        Assert.AreEqual(original.Adres, saved.Adres);
        Assert.AreEqual(NormalizePostcode(original.Postcode), NormalizePostcode(saved.Postcode));
        Assert.AreEqual(original.Plaats, saved.Plaats);
        Assert.AreEqual(original.Phone ?? "", saved.Phone ?? "");
        Assert.AreEqual(original.IsActive, saved.IsActive);
    }

    [AfterScenario]
    public async Task AfterScenario()
    {
        if (!_locationWasSaved || _originalLocation is null)
            return;

        await _locatiesPage.FillLocationDetailsAsync(
            _originalLocation.LocationName,
            _originalLocation.Adres,
            _originalLocation.Postcode,
            _originalLocation.Plaats,
            _originalLocation.Phone ?? "");

        var response = await _locatiesPage.SaveAsync(_originalLocation.Id);
        Assert.IsTrue(response.Ok, $"Locatiegegevens herstellen mislukt: {await response.TextAsync()}");
    }

    private async Task<ApiLocation[]> GetLocationsAsync()
    {
        var response = await _page.APIRequest.GetAsync(UrlFor("/api/locaties"));
        Assert.IsTrue(response.Ok, $"Locaties ophalen mislukt: {await response.TextAsync()}");

        return JsonSerializer.Deserialize<ApiLocation[]>(
                await response.TextAsync(),
                JsonOptions)
            ?? throw new InvalidOperationException("De locaties-API gaf geen geldige lijst.");
    }

    private async Task<BeheerLocatiesPage.LocationDetails> GetLocationFromApiAsync(int locationId)
    {
        var location = (await GetLocationsAsync()).SingleOrDefault(location => location.Id == locationId)
            ?? throw new InvalidOperationException($"Locatie '{locationId}' ontbreekt in de locaties-API.");

        return new BeheerLocatiesPage.LocationDetails(
            location.Id,
            location.Name,
            location.Adres,
            location.Postcode,
            location.Plaats,
            location.Phone,
            location.IsActive ? 1 : 0);
    }

    private string UrlFor(string path) => new Uri(new Uri(_page.Url), path).ToString();

    private BeheerLocatiesPage.LocationDetails GetOriginalLocation() =>
        _originalLocation
        ?? throw new InvalidOperationException("De oorspronkelijke locatiegegevens ontbreken.");

    private BeheerLocatiesPage.LocationDetails GetUpdatedLocation() =>
        _updatedLocation
        ?? throw new InvalidOperationException("De bijgewerkte locatiegegevens ontbreken.");

    private static string NormalizePostcode(string? postcode) =>
        postcode?.Replace(" ", "").ToUpperInvariant() ?? "";

    private sealed record ApiLocation(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("naam")] string Name,
        [property: JsonPropertyName("adres")] string Adres,
        [property: JsonPropertyName("postcode")] string Postcode,
        [property: JsonPropertyName("woonplaats")] string Plaats,
        [property: JsonPropertyName("telefoonnummer")] string? Phone,
        [property: JsonPropertyName("actief")] bool IsActive);
}
