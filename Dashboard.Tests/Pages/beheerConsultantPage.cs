using Microsoft.Playwright;
using System.Text.RegularExpressions;
using System.Globalization;

namespace Dashboard.Tests.Pages;

public class BeheerConsultantPage
{
    private static readonly string[] Weekdays = ["Ma", "Di", "Wo", "Do", "Vr"];
    private readonly IPage _page;

    public BeheerConsultantPage(IPage page)
    {
        _page = page;
    }

    private ILocator FirstName => _page.Locator("#setting-first-name");
    private ILocator Prefix => _page.Locator("#setting-prefix");
    private ILocator LastName => _page.Locator("#setting-last-name");
    private ILocator Email => _page.Locator("#setting-email");
    private ILocator Phone => _page.Locator("#setting-phone");
    private ILocator StartWorkday => _page.Locator("#setting-start-werkdag");
    private ILocator EndWorkday => _page.Locator("#setting-einde-werkdag");
    private ILocator ConsultantSelect => _page.Locator("#managed-consultant-select");
    private ILocator Username => _page.Locator("#setting-username");
    private ILocator DefaultLocation => _page.Locator("#setting-default-location");
    private ILocator Function => _page.Locator("#setting-role");
    private ILocator SaveButton => _page.Locator("#save-button");
    private ILocator SaveStatus => _page.Locator("#settings-status");

    public async Task OpenAsync()
    {
        await _page.GotoAsync("/beheer-consultant");
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex(@"/beheer-consultant$"));
        await Assertions.Expect(_page.Locator("#settings-eyebrow")).ToHaveTextAsync("Beheer consultants");
        await Assertions.Expect(ConsultantSelect).ToBeEnabledAsync();
    }

    public async Task SelectConsultantAsync(string username)
    {
        var optionValues = await ConsultantSelect.Locator("option").EvaluateAllAsync<string[]>(
            "options => options.map(option => option.value)");
        var optionValue = optionValues.SingleOrDefault(value =>
            value.Trim().Equals(username.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Consultant '{username}' ontbreekt in de keuzelijst.");

        await ConsultantSelect.SelectOptionAsync(optionValue);
        await Assertions.Expect(Username).ToHaveValueAsync(optionValue);
    }

    public async Task<ConsultantDetails> ReadSelectedConsultantAsync()
    {
        var workdays = new List<string>();
        foreach (var weekday in Weekdays)
        {
            if (await _page.Locator($"[data-weekday=\"{weekday}\"]").IsCheckedAsync())
                workdays.Add(weekday);
        }

        return new ConsultantDetails(
            await Username.InputValueAsync(),
            await FirstName.InputValueAsync(),
            await Prefix.InputValueAsync(),
            await LastName.InputValueAsync(),
            await Email.InputValueAsync(),
            await Phone.InputValueAsync(),
            await Function.InputValueAsync(),
            await StartWorkday.InputValueAsync(),
            await EndWorkday.InputValueAsync(),
            int.Parse(await DefaultLocation.InputValueAsync(), CultureInfo.InvariantCulture),
            string.Concat(workdays));
    }

    public async Task ExpectConsultantDetailsAsync(
        string firstName,
        string prefix,
        string lastName,
        string username,
        string workdays,
        int locationId,
        string locationName)
    {
        await Assertions.Expect(FirstName).ToHaveValueAsync(firstName);
        await Assertions.Expect(Prefix).ToHaveValueAsync(prefix);
        await Assertions.Expect(LastName).ToHaveValueAsync(lastName);
        await Assertions.Expect(Username).ToHaveValueAsync(username);
        await Assertions.Expect(DefaultLocation)
            .ToHaveValueAsync(locationId.ToString(CultureInfo.InvariantCulture));
        await Assertions.Expect(DefaultLocation.Locator("option:checked")).ToHaveTextAsync(locationName);

        foreach (var weekday in Weekdays)
        {
            var checkbox = _page.Locator($"[data-weekday=\"{weekday}\"]");
            var shouldBeChecked = workdays.Contains(weekday, StringComparison.OrdinalIgnoreCase);
            await Assertions.Expect(checkbox).ToBeCheckedAsync(new() { Checked = shouldBeChecked });
        }
    }

    public async Task FillContactAndWorkHoursAsync(
        string firstName,
        string email,
        string phone,
        string startWorkday,
        string endWorkday,
        string? function = null)
    {
        await FirstName.FillAsync(firstName);
        await Email.FillAsync(email);
        await Phone.FillAsync(phone);
        await StartWorkday.FillAsync(startWorkday);
        await EndWorkday.FillAsync(endWorkday);
        if (function is not null)
            await Function.FillAsync(function);
    }

    public async Task SetFunctionAsync(string function)
    {
        await Function.FillAsync(function);
        await Assertions.Expect(Function).ToHaveValueAsync(function);
    }

    public async Task SetLocationAsync(int locationId)
    {
        var value = locationId.ToString(CultureInfo.InvariantCulture);
        await DefaultLocation.SelectOptionAsync(value);
        await Assertions.Expect(DefaultLocation).ToHaveValueAsync(value);
    }

    public async Task SetWorkdaysAsync(string workdays)
    {
        foreach (var weekday in Weekdays)
        {
            var checkbox = _page.Locator($"[data-weekday=\"{weekday}\"]");
            if (workdays.Contains(weekday, StringComparison.OrdinalIgnoreCase))
                await checkbox.CheckAsync();
            else
                await checkbox.UncheckAsync();
        }
    }

    public async Task<IResponse> SaveAsync(string username)
    {
        var expectedPath = $"/api/consultants/{Uri.EscapeDataString(username)}";
        var saveResponseTask = _page.WaitForResponseAsync(response =>
            response.Request.Method == "PATCH"
            && Uri.TryCreate(response.Url, UriKind.Absolute, out var responseUri)
            && responseUri.AbsolutePath.Equals(expectedPath, StringComparison.OrdinalIgnoreCase));

        await SaveButton.ClickAsync();

        return await saveResponseTask;
    }

    public async Task ExpectSavedAsync() =>
        await Assertions.Expect(SaveStatus).ToHaveTextAsync("Consultantgegevens zijn opgeslagen.");

    public sealed record ConsultantDetails(
        string Username,
        string FirstName,
        string? Prefix,
        string LastName,
        string Email,
        string? Phone,
        string Function,
        string StartWorkday,
        string EndWorkday,
        int DefaultLocation,
        string Workdays);
}
