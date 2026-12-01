#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle.UseCases;

/// <summary>
/// The version editor's chrome, measured in a browser: the head height and its actions, the panel's surface, the
/// default switch and its position, and the state-driven buttons.
///
/// Every fact measures the rendered page, because a class that exists but does not apply would pass a markup check.
/// </summary>
public sealed class VersionChromeUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();
        var templateId = await box.SeedAsync("ChromeProbe");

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

        await ObserveAsync(page, templateId, circuit);
    }

    private async Task ObserveAsync(IPage page, Guid templateId, TaskCompletionSource circuit)
    {
        await page.GotoAsync($"{box!.AppAddress}/templates");
        await circuit.Task.WaitAsync(TimeSpan.FromSeconds(10));

        var card = page.Locator($"[data-template-id='{templateId}']");
        await card.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });
        await card.ClickAsync();
        await page.Locator("[data-slot='drawer']").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });
        await page.Locator("[data-slot='version-pager']").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

        // ── the head: its height, and the actions inside it ─────────────────────
        Results["HeadHeight"] = await page.Locator(".wi-drawer-head").EvaluateAsync<double>("e => e.getBoundingClientRect().height");
        Results["ToolbarHeight"] = await page.Locator(".wi-toolbar-fixed").EvaluateAsync<double>("e => e.getBoundingClientRect().height");
        Results["ActionsInHead"] = await page.Locator(".wi-drawer-head [data-slot='drawer-actions']").CountAsync();

        // ── the panel's surface ────────────────────────────────────────────────
        Results["PanelBackground"] = await page.Locator("[data-slot='metadata-panel']").EvaluateAsync<string>("e => getComputedStyle(e).backgroundColor");

        // ── the actions sit at the right of the head ───────────────────────────
        Results["ActionsAtRight"] = await page.Locator("[data-slot='drawer-actions']").EvaluateAsync<bool>(
            "a => { const head = a.closest('.wi-drawer-head').getBoundingClientRect();"
            + " const b = a.getBoundingClientRect(); return head.right - b.right < 24 && b.right > head.left + head.width / 2; }");

        // ── the state decides the buttons ──────────────────────────────────────
        Results["StateInNew"] = await page.Locator("[data-slot='drawer-actions']").EvaluateAsync<string>(
            "a => (a.textContent || '').replace(/\\s+/g, ' ').trim()");
        Results["EditInNew"] = await page.Locator("[data-slot='version-edit']").CountAsync();
        Results["SaveInNew"] = await page.Locator("[data-slot='version-save']").CountAsync();
        Results["ValidateInNew"] = await page.Locator("[data-slot='version-validate']").CountAsync();

        // ── default is a switch, and the last control on the panel ─────────────
        // A role alone cannot tell a switch from a checkbox carrying that role, which is what shipped. The track, the
        // knob and the absence of an input are what make it a switch.
        Results["DefaultIsSwitch"] = await page.Locator("[data-slot='version-default']").EvaluateAsync<bool>(
            "e => e.getAttribute('role') === 'switch'"
            + " && e.querySelector('.wi-toggle-track') !== null"
            + " && e.querySelector('.wi-toggle-knob') !== null"
            + " && e.querySelector('input') === null");
        Results["DefaultIsLast"] = await page.Locator("[data-slot='metadata-panel']").EvaluateAsync<bool>(
            "panel => { const own = panel.querySelector('[data-slot=version-default]');"
            + " if (own === null) return false;"
            + " const section = own.closest('section');"
            + " const sections = [...panel.querySelectorAll('section')];"
            + " return section !== null && sections.indexOf(section) === sections.length - 1; }");

        // ── Edit reveals Cancel and Save ───────────────────────────────────────
        // The click changes the head, so Cancel appearing is the condition to wait for - not a timer.
        if (await page.Locator("[data-slot='version-edit']").CountAsync() == 1)
        {
            await page.Locator("[data-slot='version-edit']").ClickAsync();
            await page.Locator("[data-slot='version-cancel']")
                .WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 8000 });
        }

        Results["CancelInEditing"] = await page.Locator("[data-slot='version-cancel']").CountAsync();
        Results["SaveInEditing"] = await page.Locator("[data-slot='version-save']").CountAsync();
        Results["EditInEditing"] = await page.Locator("[data-slot='version-edit']").CountAsync();
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif