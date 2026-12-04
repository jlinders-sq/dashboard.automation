using Microsoft.Playwright;
using System.Text.RegularExpressions;
using System.Globalization;

namespace Dashboard.Tests.Pages;

public class BeheerLocatiesPage
{
    private readonly IPage _page;

    public BeheerLocatiesPage(IPage page)
    {
        _page = page;
    }

    private ILocator LocationName => _page.Locator("#location-name");
    private ILocator Adres => _page.Locator("#location-address");
    private ILocator Postcode => _page.Locator("#location-postcode");
    private ILocator Plaats => _page.Locator("#location-city");
    private ILocator Phone => _page.Locator("#location-phone");

    private ILocator Actief => _page.Locator("#location-active");
    private ILocator SaveButton => _page.Locator("#save-button");
    private ILocator SaveStatus => _page.Locator("#location-status");

    private ILocator LocationSelect => _page.Locator("#location-select");

    public async Task OpenAsync()
    {
        await _page.GotoAsync("/locaties");
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex(@"/locaties$"));
        await Assertions.Expect(_page.Locator("#locations-heading")).ToHaveTextAsync("Beheer locaties");
        await Assertions.Expect(LocationSelect).ToBeEnabledAsync();
    }

    public async Task SelectLocationAsync(int locationId)
    {
        var optionValues = await LocationSelect.Locator("option").EvaluateAllAsync<string[]>(
            "options => options.map(option => option.value)");
        var expectedValue = locationId.ToString(CultureInfo.InvariantCulture);
        var optionValue = optionValues.SingleOrDefault(value =>
            value.Equals(expectedValue, StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"Locatie '{locationId}' ontbreekt in de keuzelijst.");

        await LocationSelect.SelectOptionAsync(optionValue);
        await Assertions.Expect(LocationSelect).ToHaveValueAsync(optionValue);
    }

    public async Task<LocationDetails> ReadSelectedLocationAsync()
    {
        var selectedValue = await LocationSelect.InputValueAsync();
        return new LocationDetails(
            int.Parse(selectedValue, CultureInfo.InvariantCulture),
            await LocationName.InputValueAsync(),
            await Adres.InputValueAsync(),
            await Postcode.InputValueAsync(),
            await Plaats.InputValueAsync(),
            await Phone.InputValueAsync(),
            await Actief.IsCheckedAsync() ? 1 : 0);
    }

    public async Task ExpectLocationDetailsAsync(
        string locationName,
        string address,
        string postcode,
        string city,
        string phone
    )
    {
        await Assertions.Expect(LocationName).ToHaveValueAsync(locationName);
        await Assertions.Expect(Adres).ToHaveValueAsync(address);
        await Assertions.Expect(Postcode).ToHaveValueAsync(postcode);
        await Assertions.Expect(Plaats).ToHaveValueAsync(city);
        await Assertions.Expect(Phone).ToHaveValueAsync(phone);

    }


    public async Task FillLocationDetailsAsync(
        string locationName,
        string address,
        string postcode,
        string city,
        string phone)
    {
        {
            await LocationName.FillAsync(locationName);
            await Adres.FillAsync(address);
            await Postcode.FillAsync(postcode);
            await Plaats.FillAsync(city);
            await Phone.FillAsync(phone);

        }

    }

    public async Task SetLocationActiveAsync(int actief)
    {
        if (actief == 1)
            await Actief.CheckAsync();
        else
            await Actief.UncheckAsync();
    }



    public async Task<IResponse> SaveAsync(int locationId)
    {
        var expectedPath = $"/api/locaties/{Uri.EscapeDataString(locationId.ToString(CultureInfo.InvariantCulture))}";
        var saveResponseTask = _page.WaitForResponseAsync(response =>
            response.Request.Method == "PATCH"
            && Uri.TryCreate(response.Url, UriKind.Absolute, out var responseUri)
            && responseUri.AbsolutePath.Equals(expectedPath, StringComparison.OrdinalIgnoreCase));

        await SaveButton.ClickAsync();

        return await saveResponseTask;
    }

    public async Task ExpectSavedAsync() =>
        await Assertions.Expect(SaveStatus).ToHaveTextAsync("Locatie gewijzigd.");

    public sealed record LocationDetails(
        int Id,
        string LocationName,
        string Adres,
        string Postcode,
        string Plaats,
        string? Phone,
        int IsActive);
}