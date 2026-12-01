#if NET10_0_OR_GREATER
namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US19.WorkflowApi.UseCases;

/// <summary>
/// Everything the workflow API facts need, captured once.
///
/// The fixture talks to a real Kestrel host over a socket and its own SQLite file, so the facts observe the same
/// HTTP surface a client would. Each result is recorded from a real response rather than asserted inline, which is
/// what lets one capture serve many single-assertion facts.
/// </summary>
public sealed class WorkflowApiUseCase : IAsyncLifetime
{
    private TinyToolsApiFactory? factory;

    public Dictionary<string, object> Cases { get; } = new(StringComparer.Ordinal);

    /// <summary>A workflow whose steps exercise every field the contract carries.</summary>
    public static string Definition(string marker) => $$"""
        {
          "name": "{{marker}}",
          "variables": { "Name": "Ada", "Count": 2 },
          "steps": [
            { "id": "one", "type": "template", "template": "Greeting", "output": "out.txt",
              "when": "always", "for_each": "items", "item": "entry" },
            { "id": "two", "type": "command", "command": "echo", "args": ["hi", "there"],
              "working_directory": ".", "when": "changed" }
          ]
        }
        """;

    public async ValueTask InitializeAsync()
    {
        factory = new TinyToolsApiFactory();

        using var client = factory.CreateClient();

        // ── UAC01: create and list ──────────────────────────────────────────────
        using var created = await client.PostAsJsonAsync(
            "/api/workflows", new { name = "RoundTrip", definition = Definition("first") });

        Cases["CreateStatus"] = (int)created.StatusCode;

        var workflow = await created.Content.ReadFromJsonAsync<JsonElement>();
        var workflowId = workflow.GetProperty("id").GetGuid();
        Cases["WorkflowId"] = workflowId;

        using var listed = await client.GetAsync("/api/workflows");
        var list = await listed.Content.ReadFromJsonAsync<JsonElement>();
        Cases["ListContains"] = list.EnumerateArray()
            .Any(item => item.GetProperty("id").GetGuid() == workflowId);

        // ── UAC02: the step contract round-trips ────────────────────────────────
        var defaultId = workflow.GetProperty("defaultVersionId").GetGuid();
        using var exact = await client.GetAsync($"/api/workflows/{workflowId}/versions/{defaultId}");
        var version = await exact.Content.ReadFromJsonAsync<JsonElement>();

        var definition = JsonDocument.Parse(version.GetProperty("definition").GetString()!).RootElement;
        var steps = definition.GetProperty("steps").EnumerateArray().ToList();

        Cases["StepCount"] = steps.Count;
        Cases["TemplateFields"] = steps[0].GetProperty("template").GetString() == "Greeting"
            && steps[0].GetProperty("output").GetString() == "out.txt"
            && steps[0].GetProperty("when").GetString() == "always"
            && steps[0].GetProperty("for_each").GetString() == "items"
            && steps[0].GetProperty("item").GetString() == "entry";
        Cases["CommandFields"] = steps[1].GetProperty("command").GetString() == "echo"
            && steps[1].GetProperty("args").GetArrayLength() == 2
            && steps[1].GetProperty("working_directory").GetString() == "."
            && steps[1].GetProperty("when").GetString() == "changed";
        Cases["Variables"] = definition.GetProperty("variables").GetProperty("Name").GetString() == "Ada";

        // ── UAC03: a version is immutable ──────────────────────────────────────
        using var appended = await client.PostAsync(
            $"/api/workflows/{workflowId}/versions",
            JsonContent.Create(new { name = "v2", definition = Definition("second") }));
        Cases["AppendStatus"] = (int)appended.StatusCode;

        using var reread = await client.GetAsync($"/api/workflows/{workflowId}/versions/{defaultId}");
        var rereadVersion = await reread.Content.ReadFromJsonAsync<JsonElement>();
        Cases["FirstVersionUnchanged"] =
            rereadVersion.GetProperty("definition").GetString()!.Contains("first", StringComparison.Ordinal);

        // ── UAC04: exactly one default ─────────────────────────────────────────
        var second = await appended.Content.ReadFromJsonAsync<JsonElement>();
        var secondId = second.GetProperty("id").GetGuid();

        using var chosen = await client.PutAsync(
            $"/api/workflows/{workflowId}/versions/{secondId}/default", null);
        var afterChoose = await chosen.Content.ReadFromJsonAsync<JsonElement>();

        Cases["DefaultMovedToSecond"] = afterChoose.GetProperty("defaultVersionId").GetGuid() == secondId;
        Cases["OnlyOneDefault"] = afterChoose.GetProperty("versions").EnumerateArray()
            .Count(item => item.GetProperty("isActive").GetBoolean()) == 1;

        using var cleared = await client.DeleteAsync($"/api/workflows/{workflowId}/default");
        var afterClear = await cleared.Content.ReadFromJsonAsync<JsonElement>();
        Cases["DefaultCleared"] = afterClear.GetProperty("defaultVersionId").ValueKind == JsonValueKind.Null;

        // ── UAC06: malformed payloads are refused ──────────────────────────────
        using var unknownType = await client.PostAsJsonAsync("/api/workflows", new
        {
            name = "Bad",
            definition = """{ "name": "x", "steps": [ { "type": "telepathy" } ] }""",
        });
        Cases["UnknownTypeStatus"] = (int)unknownType.StatusCode;

        using var noCommand = await client.PostAsJsonAsync("/api/workflows", new
        {
            name = "Bad2",
            definition = """{ "name": "x", "steps": [ { "type": "command" } ] }""",
        });
        Cases["MissingCommandStatus"] = (int)noCommand.StatusCode;

        using var noSteps = await client.PostAsJsonAsync("/api/workflows", new
        {
            name = "Bad3",
            definition = """{ "name": "x", "steps": [] }""",
        });
        Cases["NoStepsStatus"] = (int)noSteps.StatusCode;

        // Nothing was persisted for any refusal.
        using var afterRefusals = await client.GetAsync("/api/workflows");
        var finalList = await afterRefusals.Content.ReadFromJsonAsync<JsonElement>();
        Cases["RefusalsPersistedNothing"] = finalList.EnumerateArray()
            .All(item => !item.GetProperty("name").GetString()!.StartsWith("Bad", StringComparison.Ordinal));

        // ── UAC07: the inherited security boundary ─────────────────────────────
        // Development succeeds the requirement by design, so a status code would prove nothing here. The
        // observable is that the route group requires the same named policy the template routes use.
        Cases["WorkflowRoutesRequirePolicy"] =
            factory.Services.GetRequiredService<EndpointDataSource>()
                .Endpoints
                .OfType<RouteEndpoint>()
                .Where(endpoint => endpoint.RoutePattern.RawText?.StartsWith("api/workflows", StringComparison.Ordinal) == true)
                .All(endpoint => endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>()
                    .Any(data => data.Policy == ApiKeyPolicy.Name));
    }

    /// <summary>Reads the recorded case, failing loudly when the capture did not reach it.</summary>
    public T Case<T>(string key) => Cases.TryGetValue(key, out var value) && value is T typed
        ? typed
        : throw new InvalidOperationException(
            $"The capture did not record '{key}'. Recorded keys: {string.Join(", ", Cases.Keys)}.");

    public async ValueTask DisposeAsync()
    {
        factory?.Dispose();
        await Task.CompletedTask;
    }
}
#endif
