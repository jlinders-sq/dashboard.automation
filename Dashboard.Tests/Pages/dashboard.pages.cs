using Microsoft.Playwright;

namespace Dashboard.Tests.Pages;

public class DashboardPage
{
    private readonly IPage _page;

    // Reqnroll injecteert hier automatisch de IPage uit PlaywrightHooks
    public DashboardPage(IPage page)
    {
        _page = page;
    }

    public async Task OpenAsync(string url)
    {
        await _page.GotoAsync(url);
    }

    public ILocator LearnMoreLink => _page.GetByRole(AriaRole.Link, new() { Name = "Learn more" });
}
