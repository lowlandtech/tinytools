#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US20.WorkflowAuthoring.UseCases;

/// <summary>
/// Authoring a workflow in the browser, end to end.
///
/// It drives /workflows, the page that owns workflows. It used to drive /templates, because SPEC3362 put the
/// workflow cards and drawer there; that coupling rendered two drawers at once and mixed workflow cards into the
/// template list, so the workflow surface was moved to its own page and this journey follows it.
/// </summary>
public sealed class WorkflowJourneyUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();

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

        await page.GotoAsync($"{box.AppAddress}/workflows");
        await circuit.Task.WaitAsync(TimeSpan.FromSeconds(10));

        var workflowId = (Guid)Results["WorkflowId"]!;
        var card = page.Locator($"[data-workflow-id='{workflowId}']");

        await card.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });
        Results["CardVisible"] = true;

        await card.ClickAsync();

        // ── the step editor is the workflow's body ────────────────────────────
        await page.Locator("[data-slot='step-editor']")
            .WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15000 });

        Results["StepsRendered"] = await page.Locator("[data-slot='step-row']").CountAsync();

        var types = await page.Locator("[data-slot='step-type-chip']").AllInnerTextsAsync();
        Results["HasTemplateStep"] = types.Any(type => type.Trim() == "template");
        Results["HasCommandStep"] = types.Any(type => type.Trim() == "command");

        // ── reorder: move the command step up so it runs first ─────────────────
        await page.Locator("[data-slot='step-row'][data-step-index='1'] [data-slot='step-up']").ClickAsync();
        await page.WaitForSelectorAsync("[data-slot='step-row'][data-step-index='0'][data-step-type='command']",
            new() { Timeout = 10000 });

        var afterMove = await page.Locator("[data-slot='step-type-chip']").AllInnerTextsAsync();
        Results["CommandNowFirst"] = afterMove.FirstOrDefault()?.Trim() == "command";

        // ── remove the trailing step, leaving one ──────────────────────────────
        await page.Locator("[data-slot='step-row'][data-step-index='1'] [data-slot='step-remove']").ClickAsync();
        await page.WaitForFunctionAsync(
            "() => document.querySelectorAll(\"[data-slot='step-row']\").length === 1",
            null,
            new() { Timeout = 10000 });

        Results["AfterRemoveCount"] = await page.Locator("[data-slot='step-row']").CountAsync();

        // ── rename is part of the document, so it must survive the save ────────
        Results["NameFieldPresent"] = await page.Locator("[data-slot='workflow-name']").CountAsync() == 1;

        await page.Locator("[data-slot='workflow-name']").FillAsync("RenamedDelivery");
        await page.Locator("[data-slot='workflow-name']").PressAsync("Tab");

        // ── save appends a version rather than mutating the first ──────────────
        await page.Locator("[data-slot='workflow-save']").ClickAsync();

        await page.WaitForFunctionAsync(
            "() => document.body.innerText.includes('2 versions')",
            null,
            new() { Timeout = 20000 });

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

            // The newest version carries the rename.
            var newest = versions
                .OrderBy(version => version.GetProperty("name").GetString(), StringComparer.Ordinal)
                .Last();

            var newestRead = await client.GetAsync(
                $"/api/workflows/{workflowId}/versions/{newest.GetProperty("id").GetGuid()}");
            var newestVersion = await newestRead.Content.ReadFromJsonAsync<JsonElement>();

            var saved = JsonDocument.Parse(newestVersion.GetProperty("definition").GetString()!).RootElement;
            Results["SavedName"] = saved.GetProperty("name").GetString();
            Results["NewestVersionId"] = newest.GetProperty("id").GetGuid();
        }

        // ── the declared default is the version the editor has open ────────────
        using (var client = box.ApiClient())
        {
            var response = await client.GetAsync($"/api/workflows/{workflowId}");
            var after = await response.Content.ReadFromJsonAsync<JsonElement>();
            var defaultId = after.GetProperty("defaultVersionId");

            Results["DefaultIsOpenedVersion"] =
                defaultId.ValueKind == JsonValueKind.String
                && defaultId.GetGuid() == (Guid)Results["FirstVersionId"]!;
        }

        // ── clearing the default leaves the workflow with none ─────────────────
        await page.Locator("[data-slot='workflow-clear-default']").ClickAsync();

        using (var client = box.ApiClient())
        {
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(15);
            var cleared = false;

            // Polled against the server, which is the authority; the click is asynchronous through the circuit.
            while (DateTime.UtcNow < deadline && !cleared)
            {
                var response = await client.GetAsync($"/api/workflows/{workflowId}");
                var after = await response.Content.ReadFromJsonAsync<JsonElement>();
                cleared = after.GetProperty("defaultVersionId").ValueKind == JsonValueKind.Null;

                if (!cleared) await Task.Delay(200);
            }

            Results["DefaultCleared"] = cleared;
        }
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif
