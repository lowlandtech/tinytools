#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US16.WorkitemsLayout.UseCases;

/// <summary>
/// Captures the workspace as a browser sees it, seeded so the layout has content to show.
///
/// The reference is a specific visual arrangement: fixed command bar, paged card list, splitter,
/// right drawer with labels. A screenshot is the only honest way to check that the port produced
/// that arrangement rather than something that merely contains the right class names.
/// </summary>
public sealed class LayoutCaptureUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();

        // Seed enough templates that paging is meaningful, and label a couple so chips render.
        for (var index = 0; index < 12; index++)
            await box.SeedAsync($"Template{index:D2}");

        if (!CrudJourneyUseCase.BrowsersInstalled(out var reason))
        {
            Results["SkipReason"] = reason;
            return;
        }

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        var page = await browser.NewPageAsync(new BrowserNewPageOptions { ViewportSize = new() { Width = 1600, Height = 900 } });

        // The list is rendered by the interactive circuit, so wait for the socket before asserting.
        // A click or a locator before that sees the prerendered shell and nothing else.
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

        // Open the drawer so the labels section is in the capture.
        await page.Locator("[data-slot='card']").First.ClickAsync();
        await page.Locator("[data-slot='drawer']").WaitForAsync(new() { State = WaitForSelectorState.Visible });

        Results["Cards"] = await page.Locator("[data-slot='card']").CountAsync();
        Results["PagerText"] = await page.Locator("[data-slot='pager-text']").InnerTextAsync();
        Results["HasDrawer"] = await page.Locator("[data-slot='drawer']").CountAsync() == 1;
        Results["HasSplitter"] = await page.Locator("[data-slot='splitter']").CountAsync() == 1;
        Results["HasLabels"] = await page.Locator("[data-slot='labels']").CountAsync() == 1;

        var path = Path.Combine(Path.GetTempPath(), "tinytools-workitems-layout.png");
        await page.ScreenshotAsync(new() { Path = path, FullPage = false });
        Results["Screenshot"] = path;
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif
