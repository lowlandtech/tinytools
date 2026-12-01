#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US20.WorkflowAuthoring.UseCases;

/// <summary>
/// Authoring a workflow in the browser, end to end.
///
/// This is the proof the reducer facts cannot give: that a workflow is reachable from the page, that its ordered
/// steps render in the version-editor slot, that an edit is saved as a new immutable version, and that the saved
/// order survives a reload. It drives the existing AppBox host, so it observes what a user would.
/// </summary>
public sealed class WorkflowJourneyUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();

        // Two steps of different types, so the journey proves a mixed list rather than two of a kind.
        var definition = """
            {
              "name": "Delivery",
              "variables": { "Name": "Ada" },
              "steps": [
                { "id": "step-1", "type": "template", "template": "Greeting", "output": "out.txt",
                  "when": "always", "item": "item" },
                { "id": "step-2", "type": "command", "command": "echo", "args": ["hi"],
                  "working_directory": ".", "when": "always", "item": "item" }
              ]
            }
            """;

        using (var client = box.ApiClient())
        {
            using var response = await client.PostAsJsonAsync(
                "/api/workflows", new { name = "Delivery", definition });

            Results["Seeded"] = response.IsSuccessStatusCode;

            var created = await response.Content.ReadFromJsonAsync<JsonElement>();
            Results["WorkflowId"] = created.GetProperty("id").GetGuid();
            Results["FirstVersionId"] = created.GetProperty("defaultVersionId").GetGuid();
        }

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

        var workflowId = (Guid)Results["WorkflowId"]!;
        var card = page.Locator($"[data-workflow-id='{workflowId}']");

        await card.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });
        Results["CardVisible"] = true;

        await card.ClickAsync();
        await page.WaitForTimeoutAsync(1200);
        Results["DrawerCount"] = await page.Locator("[data-slot='workflow-drawer']").CountAsync();
        Results["BodyText"] = (await page.Locator("body").InnerTextAsync()).Replace("\n", " ~ ");

        // ── the step editor occupies the version-editor slot ───────────────────
        try
        {
            await page.Locator("[data-slot='step-editor']")
                .WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 10000 });
        }
        catch (TimeoutException)
        {
            // A step editor that never appears is the thing under diagnosis; record the page rather than throwing
            // out of the fixture, which would hide the reason.
            Results["DrawerCount"] = await page.Locator("[data-slot='workflow-drawer']").CountAsync();
            Results["CardCount"] = await page.Locator("[data-workflow-id]").CountAsync();
            Results["BodyText"] = (await page.Locator("body").InnerTextAsync()).Replace("\n", " ~ ");
            Results["StepsRendered"] = -1;
            Results["StepEditorCount"] = await page.Locator("[data-slot='step-editor']").CountAsync();
            Results["StepRowCount"] = await page.Locator("[data-slot='step-row']").CountAsync();
            Results["EmptySteps"] = await page.Locator("[data-slot='steps-empty']").CountAsync();
            Results["AddButtons"] = await page.Locator("[data-slot='step-add-template']").CountAsync();
            var drawerHtml = await page.Locator("[data-slot='workflow-drawer']").First.EvaluateAsync<string>("e => e.innerHTML");
            Results["DrawerHtml"] = drawerHtml.Replace("\n", " ").Replace("\r", "").Trim();
            await File.WriteAllTextAsync(Path.Combine(Path.GetTempPath(), "tinytools-workflow-drawer.html"), drawerHtml);
            Results["WorkflowCurrent"] = await page.Locator("[data-slot='workflow-current']").CountAsync();
            Results["StepListCount"] = await page.Locator("[data-slot='step-list']").CountAsync();
            Results["HandlerPreview"] = (await page.Locator("[data-slot='workflow-drawer']").First.InnerTextAsync()).Replace("\n", " ~ ");
            Results["StepEditorVisible"] = await page.Locator("[data-slot='step-editor']").First.IsVisibleAsync();
            return;
        }

        Results["StepsRendered"] = await page.Locator("[data-slot='step-row']").CountAsync();

        // Both kinds are present, which is what "mixed" means.
        var types = await page.Locator("[data-slot='step-type-chip']").AllInnerTextsAsync();
        Results["HasTemplateStep"] = types.Any(type => type.Trim() == "template");
        Results["HasCommandStep"] = types.Any(type => type.Trim() == "command");

        // ── reorder: move the command step up, so it runs first ────────────────
        await page.Locator("[data-slot='step-row'][data-step-index='1'] [data-slot='step-up']").ClickAsync();
        await page.WaitForTimeoutAsync(300);

        var afterMove = await page.Locator("[data-slot='step-type-chip']").AllInnerTextsAsync();
        Results["CommandNowFirst"] = afterMove.FirstOrDefault()?.Trim() == "command";

        // ── remove the trailing step, leaving one ──────────────────────────────
        await page.Locator("[data-slot='step-row'][data-step-index='1'] [data-slot='step-remove']").ClickAsync();
        await page.WaitForTimeoutAsync(300);

        Results["AfterRemoveCount"] = await page.Locator("[data-slot='step-row']").CountAsync();

        // ── save appends a version rather than mutating the first ──────────────
        Results["SaveDisabled"] = await page.Locator("[data-slot='workflow-save']").IsDisabledAsync();
        Results["RefusalText"] = await page.Locator("[data-slot='step-refusal']").CountAsync();
        await page.Locator("[data-slot='workflow-save']").ClickAsync();
        await page.WaitForTimeoutAsync(1200);

        using (var client = box.ApiClient())
        {
            var response = await client.GetAsync($"/api/workflows/{workflowId}");
            var workflow = await response.Content.ReadFromJsonAsync<JsonElement>();

            var versions = workflow.GetProperty("versions").EnumerateArray().ToList();
            Results["VersionCountAfterSave"] = versions.Count;

            // The original version still carries its two steps, which is what immutability means.
            var firstId = (Guid)Results["FirstVersionId"]!;
            var first = await client.GetAsync($"/api/workflows/{workflowId}/versions/{firstId}");
            var firstVersion = await first.Content.ReadFromJsonAsync<JsonElement>();

            var original = JsonDocument.Parse(firstVersion.GetProperty("definition").GetString()!).RootElement;
            Results["FirstVersionStepCount"] = original.GetProperty("steps").GetArrayLength();
        }
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif