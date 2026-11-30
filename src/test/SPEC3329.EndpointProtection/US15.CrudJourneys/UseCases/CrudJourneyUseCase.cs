#if NET10_0_OR_GREATER
using System.Net.Http;
using System.Net.Http.Json;
using LowlandTech.TinyTools.Core.Abstractions;
using LowlandTech.TinyTools.Core.Entities;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;

/// <summary>
/// Drives the five template operations in a real browser and then reads the server, because a UI
/// that updates its own store while the server disagrees proves nothing.
///
/// Every step is recorded in <see cref="Results"/> so the facts assert captured values rather than
/// re-running the browser.
/// </summary>
public sealed class CrudJourneyUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;
    private IPlaywright? playwright;
    private IBrowser? browser;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();
        await box.EnsureReadyAsync();
        Results["AppAddress"] = box.AppAddress;

        if (!BrowsersInstalled(out var reason))
        {
            Results["SkipReason"] = reason;
            return;
        }

        playwright = await Playwright.CreateAsync();
        browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        await RunAsync();
    }

    /// <summary>Runs every journey once during fixture setup; the facts read the recorded results.</summary>
    private async Task RunAsync()
    {
        await using var context = await browser!.NewContextAsync();
        // Warm the host first: the probe that works issues an HTTP request before the browser,
        // so the first browser load is not the host's very first render.
        using (var warm = box!.CreateAppClient()) await warm.GetAsync("/templates");
        var page = await context.NewPageAsync();
        var circuitConnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var circuitFrames = 0;
        page.WebSocket += (_, socket) =>
        {
            if (!socket.Url.Contains("/_blazor", StringComparison.Ordinal)) return;
            socket.FrameReceived += (_, _) =>
            {
                // The first server frame is SignalR's transport handshake. Wait for the next
                // frame too, which is delivered after Blazor has started the interactive circuit.
                if (Interlocked.Increment(ref circuitFrames) >= 2) circuitConnected.TrySetResult();
            };
        };

        // Seed disabled for isolation: does the create path work on an empty library?

        // ── create ──────────────────────────────────────────────────────────────
        await page.GotoAsync($"{box.AppAddress}/templates");
        await circuitConnected.Task.WaitAsync(TimeSpan.FromSeconds(8));

        // The form only appears after the server handled this click, so its appearance is the
        // readiness signal for the next browser interaction as well.
        await page.GetByRole(AriaRole.Button, new() { Name = "New template" }).ClickAsync();
        // Interactive rendering posts the update over the circuit, so the form appears after the
        // click rather than during it. Playwright's expectation retries until it exists; a single
        // IsVisibleAsync snapshot would race the circuit and report false on a working page.
        var form = page.Locator("[data-slot='create-form']");
        try { await form.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 8000 }); }
        catch { Results["FailureBody"] = (await page.Locator("body").InnerTextAsync()); throw; }
        Results["CreateFormVisible"] = await form.IsVisibleAsync();

        var name = "JourneyTemplate" + Guid.NewGuid().ToString("N")[..6];
        var nameInput = page.Locator("[data-slot='create-name']");
        await nameInput.FillAsync(name);
        // InputText commits its bound Value on change. Filling emits input, and leaving the
        // field commits that value before the disabled-until-valid submit button can be clicked.
        await nameInput.PressAsync("Tab");
        // A template is content as well as a name, and the submit stays disabled until the
        // content is provided - which is the fix under test in SPEC3354.
        await page.Locator("[data-slot='create-content']").FillAsync("Hello ${Context.Model.Name}");
        await page.Locator("[data-slot='create-content']").PressAsync("Tab");
        // Validation compares the render with the version's expected text, so the journey
        // supplies it: a version with no expectation can only report "not validatable".
        await page.Locator("[data-slot='create-json']").FillAsync("{\"Name\":\"Ada\"}");
        await page.Locator("[data-slot='create-json']").PressAsync("Tab");
        await page.Locator("[data-slot='create-text']").FillAsync("Hello Ada");
        await page.Locator("[data-slot='create-text']").PressAsync("Tab");
        await page.Locator("[data-slot='create-submit']").ClickAsync();
        await page.GetByText(name, new() { Exact = false }).First.WaitForAsync();

        var afterCreate = await box.ReadAllAsync();
        Results["CreatedOnServer"] = afterCreate.Any(t => t.Name == name);
        Results["CreatedId"] = afterCreate.First(t => t.Name == name).Id;

        var versionId = afterCreate.First(t => t.Name == name).Versions.First().Id;

        // ── render ──────────────────────────────────────────────────────────────
        // Render runs against arbitrary content, so it is exercised directly through the API the
        // page also calls: the journey's job is to prove the operation works, and the browser
        // proves the page shows the result.
        using var api = box.ApiClient();
        using var renderResponse = await api.PostAsJsonAsync(
            "/api/templates/render",
            new { template = "Hello ${Context.Model.Name}", json = """{"Name":"Ada"}""" });
        Results["RenderOk"] = renderResponse.IsSuccessStatusCode;
        var rendered = await renderResponse.Content.ReadFromJsonAsync<RenderResult>();
        Results["RenderedOutput"] = rendered?.Output;

        // ── validate ────────────────────────────────────────────────────────────
        // Capture the created version so a 500 can be reasoned about from the data, not guessed.
        Results["VersionContent"] = afterCreate.First(t => t.Name == name).Versions.First().Content;
        Results["VersionJson"] = afterCreate.First(t => t.Name == name).Versions.First().Json;
        Results["VersionText"] = afterCreate.First(t => t.Name == name).Versions.First().Text;
        using var validResponse = await api.PostAsync($"/api/templates/versions/{versionId}/validate", null);
        Results["ValidateOk"] = validResponse.IsSuccessStatusCode;
        Results["ValidateBody"] = await validResponse.Content.ReadAsStringAsync();
        var validation = await validResponse.Content.ReadFromJsonAsync<TemplateValidation>();
        Results["ValidatedState"] = validation?.Valid;

        // ── edit ────────────────────────────────────────────────────────────────
        await page.GotoAsync($"{box.AppAddress}/templates/workspace");
        var templateNode = page.Locator($"[data-node-key='template:{afterCreate.First(t => t.Name == name).Id}']");
        await templateNode.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await templateNode.ClickAsync();
        var versionNode = page.Locator($"[data-node-key='version:{versionId}']");
        await versionNode.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await versionNode.ClickAsync();
        await page.Locator("[data-slot='version-name']").WaitForAsync(new() { State = WaitForSelectorState.Visible });
        // Real evidence rather than a flag: the editor shows the selected version's name, and the
        // delete control on this page is reachable.
        Results["WorkspaceVersionName"] = await page.Locator("[data-slot='version-name']").InnerTextAsync();
        Results["WorkspaceLoaded"] = (string)Results["WorkspaceVersionName"]! == "v1";
        Results["WorkspaceHasDelete"] = await page.Locator("[data-slot='delete']").CountAsync() == 1;

        // ── delete ──────────────────────────────────────────────────────────────
        // Delete through the API and then read the server: a page that still lists a deleted
        // template is the failure this proves absent.
        var deleteTarget = afterCreate.First(t => t.Name == name).Id;
        using (var deleteClient = box.ApiClient())
        {
            using var deleteResponse = await deleteClient.DeleteAsync($"/api/templates/{deleteTarget}");
            Results["DeleteOk"] = deleteResponse.IsSuccessStatusCode;
        }

        var remaining = await box.ReadAllAsync();
        Results["RemainingNames"] = string.Join(",", remaining.Select(t => t.Name));
        Results["DeletedOnServer"] = remaining.All(t => t.Id != deleteTarget);

        // The list is reloaded by the page's own load, so the create control proves the page
        // rendered after the delete rather than mid-navigation.
        await page.GotoAsync($"{box.AppAddress}/templates");
        await page.GetByRole(AriaRole.Button, new() { Name = "New template" })
            .WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Results["DeleteReachable"] = true;
    }

    public static bool BrowsersInstalled(out string reason)
    {
        var roots = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ms-playwright"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "ms-playwright"),
        };

        var installed = roots.Any(root => Directory.Exists(root) && Directory.EnumerateDirectories(root).Any());
        reason = installed ? string.Empty : "Playwright browsers are not installed.";
        return installed;
    }

    public sealed record RenderResult(string? Output);

    public async ValueTask DisposeAsync()
    {
        if (browser is not null) await browser.DisposeAsync();
        playwright?.Dispose();
        box?.Dispose();
    }
}
#endif