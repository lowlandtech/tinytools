#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US16.WorkitemsLayout;

[Trait(Spec.SPEC, "3355")]
[Trait(Spec.SC, "02")]
[UserStory("01", "The templates workspace uses the workitems manager layout")]
public sealed class SC02_CommandBarEnter : IAsyncLifetime
{
    private TinyToolsCrudBox? box;
    private IPlaywright? playwright;
    private IBrowser? browser;
    private IPage? page;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    [Given("the workspace has a matching template")]
    private async Task GivenAsync()
    {
        box = new TinyToolsCrudBox();
        await box.EnsureReadyAsync();
        await box.SeedAsync("Template02");
        playwright = await Playwright.CreateAsync();
        browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        page = await browser.NewPageAsync();

        var circuit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frames = 0;
        page.WebSocket += (_, socket) =>
        {
            if (!socket.Url.Contains("/_blazor", StringComparison.Ordinal)) return;
            socket.FrameReceived += (_, _) =>
            {
                if (Interlocked.Increment(ref frames) >= 2) circuit.TrySetResult();
            };
        };

        await page.GotoAsync($"{box.AppAddress}/templates");
        await circuit.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await page.Locator("[data-slot='card']").First.WaitForAsync(new() { State = WaitForSelectorState.Visible });
    }

    [When("the user submits the matching search with Enter")]
    private async Task WhenAsync()
    {
        var search = page!.Locator("[data-slot='search']");
        await search.FillAsync("Template02");
        await search.PressAsync("Enter");
        await page.WaitForFunctionAsync(
            "() => document.querySelector('[data-slot=search]')?.value === ''",
            null,
            new PageWaitForFunctionOptions { Timeout = 3000 });
        Results["SearchInputAfterEnter"] = await search.InputValueAsync();
    }

    public async ValueTask InitializeAsync()
    {
        await GivenAsync();
        await WhenAsync();
    }

    [Then("the search input after Enter should be empty")]
    [Trait("UAC", "12"), Fact]
    public void UAC12_EnterClearsTheCommandBarSearch() => ((string)Results["SearchInputAfterEnter"]!).Should().BeEmpty();

    public async ValueTask DisposeAsync()
    {
        if (browser is not null) await browser.CloseAsync();
        playwright?.Dispose();
        box?.Dispose();
    }
}
#endif
