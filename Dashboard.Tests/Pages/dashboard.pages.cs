using Microsoft.Playwright;
using System.Text.RegularExpressions;

namespace Dashboard.Tests.Pages;

public class DashboardPage
{
    private readonly IPage _page;

    // Reqnroll injecteert hier automatisch de IPage uit PlaywrightHooks
    public DashboardPage(IPage page)
    {
        _page = page;
    }

    public ILocator ConsultantName => _page.Locator("#consultant-name");
    public ILocator ConsultantLocation => _page.Locator("#consultant-location");
    public ILocator TodayLabel => _page.Locator("#today-label");
    public ILocator MenuButton => _page.Locator("#dashboard-menu-toggle");
    public ILocator AccountMenu => _page.Locator("#dashboard-menu");
    public ILocator SettingsButton => _page.Locator("#settings-button");
    public ILocator LogoutButton => _page.Locator("#logout-button");
    public ILocator AppointmentDate => _page.Locator("#appointment-date");
    public ILocator AppointmentClient => _page.Locator("#appointment-client");
    public ILocator CalendarGrid => _page.Locator("#calendar-grid");
    public ILocator WeekLabel => _page.Locator("#week-label");
    public ILocator NextWeekButton => _page.Locator("#next-week");

    public async Task OpenAsync(string url)
    {
        await _page.GotoAsync(url);
    }

    public async Task ExpectConsultantDashboardLoadedAsync()
    {
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex(@"/dashboard$"));
        await Assertions.Expect(ConsultantName).Not.ToHaveTextAsync("Agenda");
        await Assertions.Expect(AppointmentDate).ToBeVisibleAsync();
        await Assertions.Expect(CalendarGrid).ToBeVisibleAsync();
    }

    public async Task ExpectConsultantIdentityAsync(string fullName, string username, string location)
    {
        await Assertions.Expect(ConsultantName).ToHaveTextAsync($"{fullName} ({username})");
        await Assertions.Expect(ConsultantLocation).ToHaveTextAsync($"Locatie: {location}");
    }

    public async Task OpenSettingsAsync()
    {
        await MenuButton.ClickAsync();
        await Assertions.Expect(LogoutButton).ToBeVisibleAsync();
        await Assertions.Expect(SettingsButton).ToBeVisibleAsync();
        await Assertions.Expect(SettingsButton).ToHaveAttributeAsync("href", "/settings");
        await SettingsButton.ClickAsync();
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex(@"/settings$"));
    }

    public ILocator LearnMoreLink => _page.GetByRole(AriaRole.Link, new() { Name = "Learn more" });
}
