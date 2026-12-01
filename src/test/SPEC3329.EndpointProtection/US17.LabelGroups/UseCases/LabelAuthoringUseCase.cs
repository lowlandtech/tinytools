#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

/// <summary>
/// The labels screen's command bar: a group is selected there, and typing a name and pressing Enter adds it as a
/// label in that group. Exclusivity is a switch. None of this is proven by markup alone, so it is driven.
/// </summary>
public sealed class LabelAuthoringUseCase : IAsyncLifetime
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

        // ── a group, then the caret menu offers it ──────────────────────────────
        await page.Locator("[data-slot='empty-new-group']").ClickAsync();
        await page.Locator("[data-slot='label-group']").WaitForAsync(new() { State = WaitForSelectorState.Visible });

        Results["ScopeNamesTheGroup"] = (await page.Locator("[data-slot='scope']").InnerTextAsync()).Trim() == "Group 1";

        await page.Locator("[data-slot='scope']").ClickAsync();
        await page.Locator("[data-slot='label-menu']").WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Results["MenuOffersGroup"] = await page.Locator("[data-slot='menu-group']").CountAsync() == 1;

        // ── the menu is searchable ──────────────────────────────────────────────
        await page.Locator("[data-slot='label-search']").FillAsync("Group 1");
        await page.WaitForFunctionAsync("() => document.querySelectorAll('[data-slot=menu-group]').length === 1");

        // Which of the two is empty: the menu, or the filtered rows?
        Results["MenuStillOpen"] = await page.Locator("[data-slot='label-menu']").CountAsync() == 1;
        Results["GroupsAfterSearch"] = await page.Locator("[data-slot='menu-group']").CountAsync();
        Results["SearchValue"] = await page.Locator("[data-slot='label-search']").InputValueAsync();
        Results["SearchKeepsMatch"] = Results["GroupsAfterSearch"] is 1;

        // Re-open the menu before filtering again: the previous fill left it open, but the click that
        // selected nothing may have closed it, and a closed menu has zero rows for the wrong reason.
        if (await page.Locator("[data-slot='label-menu']").CountAsync() == 0)
        {
            await page.Locator("[data-slot='scope']").ClickAsync();
            await page.Locator("[data-slot='label-menu']").WaitForAsync(new() { State = WaitForSelectorState.Visible });
        }

        await page.Locator("[data-slot='label-search']").FillAsync("zzz");
        await page.WaitForFunctionAsync("() => document.querySelectorAll('[data-slot=menu-group]').length === 0");

        Results["MenuOpenForNonMatch"] = await page.Locator("[data-slot='label-menu']").CountAsync() == 1;
        Results["NonMatchRows"] = await page.Locator("[data-slot='menu-group']").CountAsync();
        Results["SearchHidesNonMatch"] = Results["NonMatchRows"] is 0 && (bool)Results["MenuOpenForNonMatch"]!;

        // ── Enter adds what was typed as a label in the selected group ──────────
        await page.Locator("[data-slot='label-search']").FillAsync("urgent");
        await page.Locator("[data-slot='label-search']").PressAsync("Enter");

        await page.Locator("[data-slot='label-row']").WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Results["EnterAddedLabel"] = await page.Locator("[data-slot='label-title']").First.InputValueAsync() == "urgent";

        // The typing became the label, so the field is empty again.
        Results["InputCleared"] = (await page.Locator("[data-slot='label-search']").InputValueAsync()).Length == 0;

        // ── the per-group New label button is gone; the command bar is the way ──
        Results["NoPerGroupAddButton"] = await page.Locator("[data-slot='add-label']").CountAsync() == 0;

        // ── exclusivity is a switch ─────────────────────────────────────────────
        var toggle = page.Locator("[data-slot='group-exclusive-toggle']");
        Results["ExclusiveIsSwitch"] = await toggle.GetAttributeAsync("role") == "switch";
        Results["ExclusiveStartsOff"] = await toggle.GetAttributeAsync("aria-checked") == "false";

        await toggle.ClickAsync();
        await page.WaitForFunctionAsync("() => document.querySelector('[data-slot=group-exclusive-toggle]')?.getAttribute('aria-checked') === 'true'");
        Results["ExclusiveTogglesOn"] =
            await page.Locator("[data-slot='group-exclusive-toggle']").GetAttributeAsync("aria-checked") == "true";

        var shot = Path.Combine(Path.GetTempPath(), "tinytools-labels-authoring.png");
        await page.ScreenshotAsync(new() { Path = shot });
        Results["Screenshot"] = shot;
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif
