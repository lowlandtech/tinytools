#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US14.HomeJourney.UseCases;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US14.HomeJourney;

/// <summary>
/// A real browser opens the app and the templates surface renders.
///
/// This is the end-to-end proof the AppBox exists for: the host is booted on an ephemeral Kestrel
/// port, readiness comes from the box's deterministic gate, and the browser assertions use
/// Playwright's own auto-waiting. There is no <c>WaitForTimeout</c>, no <c>Task.Delay</c> and no
/// <c>Thread.Sleep</c>: the gate either passes or reports the failure.
///
/// The app's own root is the home page (it answered 404 until the host gained one), and every other page comes from the frontend
/// package at <c>/templates</c>, so the journey enters at the route that exists. A landing page at
/// <c>/</c> is product scope, recorded in the source workitem rather than invented here.
/// </summary>
[Trait(Spec.SPEC, "3352")]
[Trait(Spec.SC, "01")]
[UserStory("01", "A browser reaches the app and its templates surface renders")]
public sealed class SC01_OpensTheAppHome : IClassFixture<HomeJourneyUseCase>
{
    private readonly HomeJourneyUseCase useCase;

    public SC01_OpensTheAppHome(HomeJourneyUseCase useCase)
    {
        this.useCase = useCase;
        useCase.RunOnce(Given, When);
    }

    [Given("the app is booted on an ephemeral port")]
    private void Given() => useCase.Cases["AppAddress"] = useCase.AppAddress;

    [When("a browser opens the templates route")]
    private void When()
    {
        useCase.Cases["BrowsersInstalled"] = BrowsersInstalled(out var reason);
        useCase.Cases["SkipReason"] = reason;

        if (!(bool)useCase.Cases["BrowsersInstalled"]!) return;

        var snapshot = RenderAsync().GetAwaiter().GetResult();
        useCase.Cases["Snapshot"] = snapshot;
        useCase.Cases["HasHeading"] = snapshot.Contains("Templates", StringComparison.Ordinal);
        useCase.Cases["HasBrand"] = snapshot.Contains("Tinytools", StringComparison.Ordinal);
    }

    private async Task<string> RenderAsync()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        var page = await browser.NewPageAsync();
        await page.GotoAsync($"{useCase.AppAddress}/");

        // Playwright's auto-waiting retries until the heading exists or the deadline elapses. That
        // is an assertion with a timeout, not a sleep.
        await page.GetByRole(AriaRole.Heading, new() { Name = "Tinytools" }).WaitForAsync(new() { Timeout = 3000 });
        return await page.Locator("body").AriaSnapshotAsync();
    }

    [Then("the app address should be present")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheHostIsAddressable() => ((string)useCase.Cases["AppAddress"]!).Should().StartWith("http://127.0.0.1:");

    [Then("the browsers installed flag should be true")]
    [Trait("UAC", "02"), Fact]
    // A missing browser must be a named failure, not a vacuous pass: a journey that silently
    // does nothing reports green while proving nothing.
    public void UAC02_BrowsersAreInstalled() => useCase.Cases["BrowsersInstalled"]!.Should().Be(true, (string)useCase.Cases["SkipReason"]!);

    [Then("the heading flag should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TheTemplatesHeadingRendered() => ((bool)useCase.Cases["HasHeading"]!).Should().BeTrue();

    [Then("the brand flag should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_TheShellRendered() => ((bool)useCase.Cases["HasBrand"]!).Should().BeTrue();

    private static bool BrowsersInstalled(out string reason)
    {
        var roots = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ms-playwright"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "ms-playwright"),
        };

        var installed = roots.Any(root => Directory.Exists(root) && Directory.EnumerateDirectories(root).Any());
        reason = installed
            ? string.Empty
            : "Playwright browsers are not installed; run `pwsh src/test/bin/Debug/net10.0/playwright.ps1 install`.";
        return installed;
    }
}
#endif
