using Microsoft.Playwright;
using System.Text.RegularExpressions;

namespace Dashboard.Tests.Pages;

public class SettingsPage
{
    private readonly IPage _page;

    public SettingsPage(IPage page)
    {
        _page = page;
    }

    private ILocator FirstName => _page.Locator("#setting-first-name");
    private ILocator Email => _page.Locator("#setting-email");
    private ILocator Phone => _page.Locator("#setting-phone");
    private ILocator StartWorkday => _page.Locator("#setting-start-werkdag");
    private ILocator EndWorkday => _page.Locator("#setting-einde-werkdag");
    private ILocator SaveButton => _page.Locator("#save-button");
    private ILocator SaveStatus => _page.Locator("#settings-status");

    public async Task OpenAsync()
    {
        await _page.GotoAsync("/settings");
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex(@"/settings$"));
        await Assertions.Expect(_page.Locator("#settings-title")).ToHaveTextAsync("Instellingen");
    }

    public async Task FillContactAndWorkHoursAsync(
        string firstName,
        string email,
        string phone,
        string startWorkday,
        string endWorkday)
    {
        await FirstName.FillAsync(firstName);
        await Email.FillAsync(email);
        await Phone.FillAsync(phone);
        await StartWorkday.FillAsync(startWorkday);
        await EndWorkday.FillAsync(endWorkday);
    }

    public async Task SaveAsync()
    {
        // Start listening before clicking so a fast response is not missed.
        var pageUri = new Uri(_page.Url);
        Console.WriteLine($"[Playwright {DateTimeOffset.UtcNow:O}] Settings page {pageUri.GetLeftPart(UriPartial.Path)}");
        var invalidControls = await _page.Locator(":invalid").EvaluateAllAsync<string[]>(
            "elements => elements.map(element => element.id || element.getAttribute('name') || element.tagName)");
        Console.WriteLine(
            $"[Playwright {DateTimeOffset.UtcNow:O}] Invalid controls before save: " +
            (invalidControls.Length == 0 ? "none" : string.Join(", ", invalidControls)));
        var saveResponseTask = _page.WaitForResponseAsync(response =>
            response.Url == new Uri(new Uri(_page.Url), "/api/consultant/settings").ToString()
            && response.Request.Method == "PATCH");

        Console.WriteLine($"[Playwright {DateTimeOffset.UtcNow:O}] Save button click started");
        await SaveButton.ClickAsync();
        Console.WriteLine($"[Playwright {DateTimeOffset.UtcNow:O}] Save button click completed; waiting for PATCH response");

        var saveResponse = await saveResponseTask;
        Assert.IsTrue(saveResponse.Ok, $"Instellingen opslaan mislukt: {await saveResponse.TextAsync()}");
        await Assertions.Expect(SaveStatus).ToHaveTextAsync("Instellingen zijn opgeslagen.");
    }
}
