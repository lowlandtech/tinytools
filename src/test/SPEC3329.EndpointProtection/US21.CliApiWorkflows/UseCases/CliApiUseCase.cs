#if NET10_0_OR_GREATER
namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US21.CliApiWorkflows.UseCases;

/// <summary>
/// Runs the CLI as a process, the way an agent would.
///
/// API mode is a process-level behaviour: it reads argv, resolves a version over HTTP, prints the ids and writes
/// files under a root. Nothing about that is observable from inside the test assembly, so it is driven as a
/// subprocess against a real API.
/// </summary>
public sealed class CliApiUseCase : IAsyncLifetime, IDisposable
{
    private readonly string work = Path.Combine(Path.GetTempPath(), $"tinytools-cli-{Guid.NewGuid():N}");
    private TinyToolsApiFactory? api;
    private bool captured;

    public Dictionary<string, object> Cases { get; } = new(StringComparer.Ordinal);

    /// <summary>The repository root, so the CLI project can be located regardless of the test's own path.</summary>
    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "tinytools.slnx")))
            directory = directory.Parent;

        return directory?.FullName
            ?? throw new InvalidOperationException("Repository root not reachable.");
    }

    public async ValueTask InitializeAsync()
    {
        Directory.CreateDirectory(work);
        await File.WriteAllTextAsync(Path.Combine(work, "Greeting.tpl"), "Hello ${Context.Model.Name}");
        await File.WriteAllTextAsync(Path.Combine(work, "model.json"), """{"Name":"Ada"}""");

        api = new TinyToolsApiFactory();

        using var client = api.CreateClient();

        // A template step naming a template in the local root, so the run writes a real file locally.
        var definition = """
            {
              "name": "Pinned",
              "variables": { "Name": "Ada" },
              "steps": [
                { "id": "render", "type": "template", "template": "Greeting.tpl",
                  "output": "greeting.txt", "when": "always", "item": "item" }
              ]
            }
            """;

        using var created = await client.PostAsJsonAsync(
            "/api/workflows", new { name = "Pinned", definition });

        var workflow = await created.Content.ReadFromJsonAsync<JsonElement>();
        var workflowId = workflow.GetProperty("id").GetGuid();
        var versionId = workflow.GetProperty("defaultVersionId").GetGuid();

        Cases["WorkflowId"] = workflowId;
        Cases["VersionId"] = versionId;

        // ── an explicit pinned version ──────────────────────────────────────────
        var pinned = await RunAsync(api.ServerAddress, workflowId, versionId);
        Cases["PinnedExit"] = pinned.Exit;
        Cases["PinnedReportsVersion"] = pinned.Output.Contains(versionId.ToString(), StringComparison.Ordinal);
        Cases["PinnedWroteOutput"] = File.Exists(Path.Combine(work, "greeting.txt"));

        // ── no version given: the server default is resolved and reported ───────
        var resolved = await RunAsync(api.ServerAddress, workflowId, null);
        Cases["ResolvedExit"] = resolved.Exit;
        Cases["ResolvedReportsVersion"] = resolved.Output.Contains(versionId.ToString(), StringComparison.Ordinal);

        // ── a refused command: non-zero, and the credential stays out of argv ──
        var commandDefinition = """
            {
              "name": "Refused",
              "variables": {},
              "steps": [
                { "id": "run", "type": "command", "command": "echo", "args": ["hi"],
                  "workingDirectory": ".", "when": "always", "item": "item" }
              ]
            }
            """;

        using var refusedCreated = await client.PostAsJsonAsync(
            "/api/workflows", new { name = "Refused", definition = commandDefinition });

        var refusedWorkflow = await refusedCreated.Content.ReadFromJsonAsync<JsonElement>();
        var refusedId = refusedWorkflow.GetProperty("id").GetGuid();

        var refused = await RunAsync(api.ServerAddress, refusedId, null);
        Cases["RefusedExit"] = refused.Exit;
        Cases["RefusedFailed"] = refused.Exit != 0;
        Cases["RefusedMessage"] = refused.Output.Contains("trusted command list", StringComparison.OrdinalIgnoreCase);
        Cases["CredentialNotInArgv"] = !refused.CommandLine.Contains("dev-key", StringComparison.Ordinal);

        // ── an unknown workflow is refused, not silently run ────────────────────
        var missing = await RunAsync(api.ServerAddress, Guid.NewGuid(), null);
        Cases["MissingExit"] = missing.Exit;
        Cases["MissingFailed"] = missing.Exit != 0;

        // ── file mode still works ───────────────────────────────────────────────
        var workflowFile = Path.Combine(work, "Workflow.yml");
        await File.WriteAllTextAsync(
            workflowFile,
            "name: Local\nsteps:\n  - id: render\n    type: template\n    template: Greeting.tpl\n    output: local.txt\n");

        var fileMode = await RunFileModeAsync(workflowFile);
        Cases["FileModeExit"] = fileMode.Exit;
        Cases["FileModeWroteOutput"] = File.Exists(Path.Combine(work, "local.txt"));

        captured = true;
    }

    /// <summary>Runs API mode as an agent would, with the credential in the environment.</summary>
    private async Task<(int Exit, string Output, string CommandLine)> RunAsync(
        string baseUrl, Guid workflowId, Guid? versionId)
    {
        var arguments = new List<string>
        {
            "run", "--project", Path.Combine(Root(), "src", "cli", "LowlandTech.TinyTools.Cli.csproj"),
            "-c", "Release", "--no-build", "--no-launch-profile", "--",
            "generate", "--api", baseUrl, "--workflow", workflowId.ToString(),
            "--templates", work, "--root", work,
        };

        if (versionId is { } id) arguments.AddRange(["--version", id.ToString()]);

        var (exit, output) = await ExecuteAsync(arguments);
        return (exit, output, string.Join(' ', arguments));
    }

    private static async Task<(int Exit, string Output)> RunFileModeAsync(string workflowFile)
    {
        var arguments = new List<string>
        {
            "run", "--project", Path.Combine(Root(), "src", "cli", "LowlandTech.TinyTools.Cli.csproj"),
            "-c", "Release", "--no-build", "--no-launch-profile", "--",
            "generate", workflowFile, "--root", Path.GetDirectoryName(workflowFile)!,
        };

        return await ExecuteAsync(arguments);
    }

    private static async Task<(int Exit, string Output)> ExecuteAsync(
        IReadOnlyList<string> arguments, string? workingDirectory = null)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = workingDirectory ?? Root(),
        };

        foreach (var argument in arguments) startInfo.ArgumentList.Add(argument);

        // The credential comes from the environment, never argv: a secret in a process list is a leaked secret.
        startInfo.Environment["TINYTOOLS_API_KEY"] = "dev-key";

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("The CLI process could not be started.");

        var standardOutput = await process.StandardOutput.ReadToEndAsync();
        var standardError = await process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();

        return (process.ExitCode, standardOutput + standardError);
    }

    public T Case<T>(string key) => Cases.TryGetValue(key, out var value) && value is T typed
        ? typed
        : throw new InvalidOperationException(
            $"The capture did not record '{key}'. Recorded keys: {string.Join(", ", Cases.Keys)}.");

    public async ValueTask DisposeAsync()
    {
        api?.Dispose();

        try
        {
            if (Directory.Exists(work)) Directory.Delete(work, recursive: true);
        }
        catch (IOException)
        {
            // A locked file on a slow runner is not worth failing a test over.
        }

        await Task.CompletedTask;
    }

    public void Dispose() => api?.Dispose();
}
#endif