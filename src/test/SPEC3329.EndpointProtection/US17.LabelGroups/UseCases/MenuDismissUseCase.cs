#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

/// <summary>
/// Proves a menu can always be dismissed, both ways the reference allows: Escape and an outside press.
/// A menu that opens and cannot close is a trap, so this is a defect worth its own journey.
/// </summary>
public sealed class MenuDismissUseCase : IAsyncLifetime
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

        await page.GotoAsync($"{box.AppAddress}/templates/labels");
        await circuit.Task.WaitAsync(TimeSpan.FromSeconds(10));

        var caret = page.Locator("[data-slot='scope']");
        var menu = page.Locator("[data-slot='label-menu']");

        // ── Escape ──────────────────────────────────────────────────────────────
        await caret.ClickAsync();
        await menu.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Results["MenuOpened"] = true;

        // Record what the DOM says before and after, plus where focus actually is. Guessing at focus has
        // already cost several attempts; the document can simply be asked.
        Results["FocusBefore"] = await page.EvaluateAsync<string>(
            "() => document.activeElement ? (document.activeElement.getAttribute('data-slot') || document.activeElement.tagName) : 'none'");

        await page.Keyboard.PressAsync("Escape");
        await page.WaitForTimeoutAsync(300);

        Results["MenuAfterEscape"] = await menu.CountAsync();
        Results["EscapeCloses"] = Results["MenuAfterEscape"] is 0;

        // ── outside press ───────────────────────────────────────────────────────
        await caret.ClickAsync();
        await menu.WaitForAsync(new() { State = WaitForSelectorState.Visible });

        // A press near the bottom of the page, far from the menu.
        await page.Mouse.ClickAsync(200, 700);

        // Wait for the re-render rather than reading the count in the same tick as the click: the first
        // version of this read reported False for a menu that had already closed.
        await page.WaitForTimeoutAsync(300);
        Results["OutsideCloses"] = await menu.CountAsync() == 0;
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif
