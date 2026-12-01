#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

/// <summary>
/// The template command bar's menu, in both states.
///
/// With nothing selected it offers Search; with a template selected the third row becomes New version, which is the
/// action that selection makes available, and it shows the Enter shortcut it is bound to.
/// </summary>
public sealed class TemplateMenuUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();
        await box.SeedAsync("MenuProbe");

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

        await page.GotoAsync($"{box.AppAddress}/templates");
        await circuit.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await page.Locator("[data-slot='card']").First.WaitForAsync(new() { State = WaitForSelectorState.Visible });

        var scope = page.Locator("[data-slot='scope']");
        var menu = page.Locator("[data-slot='command-menu']");

        // ── nothing selected: Search is offered, New version is not ─────────────
        await scope.ClickAsync();
        await menu.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Results["SearchRowWithoutSelection"] = await page.Locator("[data-slot='cmd-search']").CountAsync();
        Results["NewVersionWithoutSelection"] = await page.Locator("[data-slot='cmd-new-version']").CountAsync();

        await scope.ClickAsync();

        // ── a template selected: New version replaces Search ────────────────────
        await page.Locator("[data-slot='card']").First.ClickAsync();
        await page.Locator("[data-slot='drawer']").WaitForAsync(new() { State = WaitForSelectorState.Visible });

        await scope.ClickAsync();
        await menu.WaitForAsync(new() { State = WaitForSelectorState.Visible });

        Results["NewVersionWithSelection"] = await page.Locator("[data-slot='cmd-new-version']").CountAsync();
        Results["SearchRowWithSelection"] = await page.Locator("[data-slot='cmd-search']").CountAsync();
        Results["ShowsShortcut"] = (await page.Locator("[data-slot='cmd-new-version']").InnerTextAsync())
            .Contains("Enter", StringComparison.Ordinal);

        // ── the row creates a version ───────────────────────────────────────────
        // Versions are a paged list, so its pager text carries the count.
        var pager = "[data-slot='version-pager-text']";
        Results["VersionsBefore"] = await page.Locator(pager).InnerTextAsync();

        await page.Locator("[data-slot='cmd-new-version']").ClickAsync();
        await page.WaitForFunctionAsync(
            "() => document.querySelector('[data-slot=version-pager-text]')?.textContent?.includes('2 versions') === true");

        Results["VersionsAfter"] = await page.Locator(pager).InnerTextAsync();
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif
