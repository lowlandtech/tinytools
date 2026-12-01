#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle.UseCases;

/// <summary>
/// The reordered panel and the GitHub-style label editor, measured in a browser.
///
/// Default must be the last section and a switch; the label section must show the catalogue inline, filter it as
/// the user types, and create-and-apply from the field. A section that renders but sits in the wrong place, or a
/// list that never filters, fails here.
/// </summary>
public sealed class PanelLabelEditorUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();
        var templateId = await box.SeedAsync("PanelProbe");

        if (!CrudJourneyUseCase.BrowsersInstalled(out var reason))
        {
            Results["SkipReason"] = reason;
            return;
        }

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1600, Height = 900 } });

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
        await page.Locator($"[data-template-id='{templateId}']").ClickAsync();
        await page.Locator("[data-slot='drawer']").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

        // ── Default is last and a switch ────────────────────────────────────────
        Results["Sections"] = await page.Locator("[data-slot='metadata-panel']").EvaluateAsync<string>(
            "panel => [...panel.querySelectorAll('section')]"
            + " .map((s, i) => i + ':' + (s.getAttribute('data-slot') || s.className) + (s.querySelector('[data-slot=version-default]') ? '**' : ''))"
            + " .join(' ~ ')");

        Results["DefaultIsSwitch"] = await page.Locator("[data-slot='version-default']")
            .GetAttributeAsync("role") == "switch";
        Results["DefaultIsLastSection"] = await page.Locator("[data-slot='metadata-panel']").EvaluateAsync<bool>(
            "panel => { const own = panel.querySelector('[data-slot=version-default]');"
            + " if (own === null) return false;"
            + " const section = own.closest('section');"
            + " const sections = [...panel.querySelectorAll('section')];"
            + " return section !== null && sections.indexOf(section) === sections.length - 1; }");

        // ── the label editor is inline, not behind a trigger ────────────────────
        Results["CatalogueInline"] = await page.Locator("[data-slot='label-catalogue']").CountAsync();
        Results["NoPickerTrigger"] = await page.Locator("[data-slot='label-picker-trigger']").CountAsync();

        // ── filtering ───────────────────────────────────────────────────────────
        var options = page.Locator("[data-slot='label-option']");
        Results["OptionsBeforeTyping"] = await options.CountAsync();

        await page.Locator("[data-slot='label-new']").FillAsync("ZzzNothing");
        await page.Locator("[data-slot='label-new']").PressAsync("Tab");
        Results["OptionsAfterNoMatch"] = await options.CountAsync();

        await page.Locator("[data-slot='label-new']").FillAsync("");
        await page.Locator("[data-slot='label-new']").PressAsync("Tab");

        // ── create-and-apply from the field ────────────────────────────────────
        await page.Locator("[data-slot='label-new']").FillAsync("fromField");
        await page.Locator("[data-slot='label-create']").ClickAsync();
        await page.WaitForTimeoutAsync(700);

        var chips = await page.Locator("[data-slot='labels'] [data-slot='label']").AllInnerTextsAsync();
        Results["CreatedAndApplied"] = chips.Any(text => text.Contains("fromField", StringComparison.OrdinalIgnoreCase));
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif