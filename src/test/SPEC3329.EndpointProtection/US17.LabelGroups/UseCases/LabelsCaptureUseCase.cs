#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

/// <summary>
/// Captures the labels screen in both states the reference defines: empty, where it teaches the model, and
/// populated, where a group row carries type, exclusivity, default and formula with its labels nested below.
/// </summary>
public sealed class LabelsCaptureUseCase : IAsyncLifetime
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

        // ── the empty state ─────────────────────────────────────────────────────
        await page.GotoAsync($"{box.AppAddress}/templates/labels");
        await circuit.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await page.Locator("[data-slot='labels-empty']").WaitForAsync(new() { State = WaitForSelectorState.Visible });

        Results["EmptyTeachesModel"] = (await page.Locator("[data-slot='labels-empty']").InnerTextAsync())
            .Contains("Groups hold labels", StringComparison.Ordinal);

        var emptyShot = Path.Combine(Path.GetTempPath(), "tinytools-labels-empty.png");
        await page.ScreenshotAsync(new() { Path = emptyShot });
        Results["EmptyScreenshot"] = emptyShot;

        // ── create a group, then a label, and prove the row carries the model ───
        await page.Locator("[data-slot='empty-new-group']").ClickAsync();
        await page.Locator("[data-slot='label-group']").WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Results["GroupAppeared"] = await page.Locator("[data-slot='label-group']").CountAsync() == 1;

        // Labels are authored through the selected group in the command bar. Keep this browser
        // journey on that supported path instead of targeting the removed per-group add button.
        var labelInput = page.Locator("[data-slot='label-search']");
        await labelInput.FillAsync("Label 1");
        await labelInput.PressAsync("Enter");
        await page.Locator("[data-slot='label-row']").WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Results["LabelAppeared"] = await page.Locator("[data-slot='label-row']").CountAsync() == 1;


        Results["GroupHasType"] = await page.Locator("[data-slot='group-type']").CountAsync() == 1;
        Results["GroupHasFormula"] = await page.Locator("[data-slot='group-formula-select']").CountAsync() == 1;
        Results["GroupHasExclusiveToggle"] = await page.Locator("[data-slot='group-exclusive-toggle']").CountAsync() == 1;
        Results["GroupHasValue"] = await page.Locator("[data-slot='group-value']").InnerTextAsync();
        Results["LabelHasColor"] = await page.Locator("[data-slot='label-color']").CountAsync() == 1;
        Results["LabelHasValue"] = await page.Locator("[data-slot='label-value']").CountAsync() == 1;

        var populatedShot = Path.Combine(Path.GetTempPath(), "tinytools-labels-populated.png");
        await page.ScreenshotAsync(new() { Path = populatedShot });
        Results["PopulatedScreenshot"] = populatedShot;
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif
