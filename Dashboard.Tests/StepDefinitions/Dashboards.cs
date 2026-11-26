using Dashboard.Tests.Pages;
using Microsoft.Playwright;
using Reqnroll;

namespace Dashboard.Tests.StepDefinitions;

[Binding]
public class DashboardSteps
{
    private readonly DashboardPage _dashboardPage;

    // Reqnroll maakt automatisch DashboardPage aan inclusief de actieve IPage
    public DashboardSteps(DashboardPage dashboardPage)
    {
        _dashboardPage = dashboardPage;
    }

    [Given(@"ik navigeer naar ""(.*)""")]
    public async Task GivenIkNavigeerNaar(string url)
    {
        await _dashboardPage.OpenAsync(url);
    }

    [Then(@"zie ik de link ""(.*)""")]
    public async Task ThenZieIkDeLink(string linkTekst)
    {
        await Assertions.Expect(_dashboardPage.LearnMoreLink).ToHaveTextAsync(linkTekst);
    }
}
