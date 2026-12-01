#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US20.WorkflowAuthoring.UseCases;

/// <summary>
/// A workflow is reachable and can be created from the UI.
///
/// The reported defect was the opposite: a home page with no Workflows entry, no route for workflows to live at, and
/// no control anywhere that could create one - `CreateAsync` existed and was never called. This proves all three,
/// because each alone would leave the feature unreachable.
/// </summary>
public sealed class WorkflowReachableUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();

        if (!CrudJourneyUseCase.BrowsersInstalled(out var reason))
        {
            Results["SkipReason"] = reason;
            return;
        }

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        var page = await browser.NewPageAsync(new BrowserNewPageOptions { ViewportSize = new() { Width = 1600, Height = 900 } });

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

        // ── the home page names workflows ───────────────────────────────────────
        await page.GotoAsync($"{box.AppAddress}/");
        await circuit.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Results["HomeLinksWorkflows"] = await page.Locator("[data-slot='home-workflows-link']").CountAsync() == 1;
        Results["NavLinksWorkflows"] = await page.Locator("[data-slot='nav-workflows']").CountAsync() == 1;

        // ── the link is a real route, not a dead href ──────────────────────────
        await page.Locator("[data-slot='home-workflows-link']").ClickAsync();
        await page.Locator("[data-slot='new-workflow']")
            .WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

        Results["WorkflowsPageReached"] = page.Url.EndsWith("/workflows", StringComparison.OrdinalIgnoreCase);

        // ── creation works from the UI ─────────────────────────────────────────
        await page.Locator("[data-slot='new-workflow-name']").FillAsync("FromThePage");
        await page.Locator("[data-slot='new-workflow-name']").PressAsync("Tab");
        await page.Locator("[data-slot='new-workflow']").ClickAsync();

        // The workflow it just made is opened, so the drawer is the observable.
        await page.Locator("[data-slot='workflow-name']")
            .WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

        Results["CreatedAndOpened"] = true;
        Results["CreatedName"] = await page.Locator("[data-slot='workflow-name']").InputValueAsync();

        using (var client = box.ApiClient())
        {
            var response = await client.GetAsync("/api/workflows");
            var list = await response.Content.ReadFromJsonAsync<JsonElement>();

            Results["PersistedCount"] = list.EnumerateArray()
                .Count(item => item.GetProperty("name").GetString() == "FromThePage");
        }
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif