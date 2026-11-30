#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;

/// <summary>
/// A browser diagnostic: it records console output, page errors and the DOM around the create
/// button before and after a click, so a silent failure becomes a named one.
///
/// This exists because the same click works under bUnit and the same page serves a
/// <c>"type":"server"</c> descriptor over HTTP, yet the browser never sees the form. Those two
/// facts together mean the page is interactive and the handler is bound, so the gap is in what the
/// browser reports - which is exactly what this records.
/// </summary>
public sealed class BrowserProbeUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();

        if (!CrudJourneyUseCase.BrowsersInstalled(out var reason))
        {
            Results["Console"] = reason;
            return;
        }

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        var page = await browser.NewPageAsync();

        var console = new List<string>();
        page.Console += (_, message) => console.Add($"{message.Type}: {message.Text}");
        page.PageError += (_, error) => console.Add($"pageerror: {error}");

        await page.GotoAsync($"{box.AppAddress}/templates");

        // Let the circuit connect before clicking. A bounded wait, well inside the timer allowance.
        await Task.Delay(500);

        Results["HasBlazorGlobal"] = await page.EvaluateAsync<bool>("() => typeof window.Blazor !== 'undefined'");

        var button = page.GetByRole(AriaRole.Button, new() { Name = "New template" });
        Results["ButtonCount"] = await button.CountAsync();
        await button.First.ClickAsync();

        await Task.Delay(500);

        Results["FormAfterClick"] = await page.Locator("[data-slot='create-form']").CountAsync();
        Results["Console"] = string.Join(" || ", console.Take(12));
        Results["BodySnippet"] = (await page.Locator("body").InnerTextAsync()) is var body && body.Length > 260
            ? body[..260]
            : body;
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif
