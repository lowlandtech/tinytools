
const string Usage = """
    tinytools generate <workflow.yml> [--model model.json] [--root directory] [--templates directory]
    tinytools generate --api <url> --workflow <id> [--version <id>] [--model model.json] [--root directory] [--templates directory]
    tinytools render <template> [<template>...] --output <file> | --out-dir <dir> [--model model.json] [--root directory]
    tinytools test <directory> [--approve]
    tinytools watch <template> --output <file> [--model model.json] [--root directory]
    tinytools --version

    A template of `-` is read from stdin, so a pipeline can render without a file.
    """;

// The tool reports its own version, so a consumer can record which build produced an artefact.
if (args.Length == 1 && args[0] == "--version")
{
    Console.WriteLine(ToolVersion());
    return 0;
}

if (args.Length == 0 || args[0] is "--help" or "-h")
{
    Console.WriteLine(Usage);
    return 0;
}

if (string.Equals(args[0], "test", StringComparison.OrdinalIgnoreCase))
{
    return RunTest(args);
}

if (string.Equals(args[0], "render", StringComparison.OrdinalIgnoreCase))
{
    return RunRender(args);
}

if (string.Equals(args[0], "watch", StringComparison.OrdinalIgnoreCase))
{
    return await RunWatch(args);
}

if (!string.Equals(args[0], "generate", StringComparison.OrdinalIgnoreCase) || args.Length < 2)
{
    Console.Error.WriteLine(Usage);
    return 2;
}

// API mode takes its definition from the server, so there is no file to resolve first.
if (args.Length > 1 && args[1] == "--api")
{
    return await RunApiWorkflowAsync(args);
}

var workflowFile = Path.GetFullPath(args[1]);
var root = Directory.GetCurrentDirectory();
var templateRoot = Path.GetDirectoryName(workflowFile) ?? root;
string? modelFile = null;
for (var i = 2; i < args.Length; i++)
{
    if (args[i] == "--model" && i + 1 < args.Length) modelFile = args[++i];
    else if (args[i] == "--root" && i + 1 < args.Length) root = args[++i];
    else if (args[i] == "--templates" && i + 1 < args.Length) templateRoot = args[++i];
}

try
{
    var yaml = await File.ReadAllTextAsync(workflowFile);
    var deserializer = new DeserializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance).Build();
    var workflow = deserializer.Deserialize<WorkflowDefinition>(yaml) ?? throw new InvalidOperationException("Workflow is empty.");
    object? model = modelFile is null ? null : ToModel(JsonSerializer.Deserialize<JsonElement>(await File.ReadAllTextAsync(modelFile)));
    var runner = new WorkflowRunner();
    var result = await runner.RunAsync(
        workflow,
        root,
        model,
        (step, stepRoot, cancellationToken) => WorkflowCommandExecutor.RunAsync(step, stepRoot, cancellationToken),
        templateRootDirectory: templateRoot);
    foreach (var step in result.Steps) Console.WriteLine($"{(step.Changed ? "changed" : "unchanged"),-9} {step.Id ?? step.Type}: {step.Message}");
    return 0;
}
catch (WorkflowCommandRefusedException refused)
{
    // The policy is a refusal, not a crash: name the value and exit with its own code.
    Console.Error.WriteLine(refused.Message);
    return 3;
}
catch (Exception error) when (error is InvalidOperationException or IOException or FileNotFoundException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

/// <summary>
/// Runs a workflow whose definition comes from a running Tinytools API.
///
/// The definition is fetched, then executed by the same runner, command executor and path confinement that file mode
/// uses. Nothing about the workflow runs on the server: the API returned bytes.
/// </summary>
static async Task<int> RunApiWorkflowAsync(string[] args)
{
    var baseUrl = string.Empty;
    Guid? workflowId = null;
    Guid? versionId = null;
    string? modelFile = null;
    var root = Directory.GetCurrentDirectory();
    var templateRoot = Directory.GetCurrentDirectory();

    for (var i = 1; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "--workflow" when i + 1 < args.Length:
                workflowId = Guid.Parse(args[++i]);
                break;
            case "--version" when i + 1 < args.Length:
                versionId = Guid.Parse(args[++i]);
                break;
            case "--model" when i + 1 < args.Length:
                modelFile = args[++i];
                break;
            case "--root" when i + 1 < args.Length:
                root = args[++i];
                break;
            case "--templates" when i + 1 < args.Length:
                templateRoot = args[++i];
                break;
            case "--api" when i + 1 < args.Length:
                baseUrl = args[++i];
                break;
        }
    }

    if (string.IsNullOrWhiteSpace(baseUrl) || workflowId is not { } id)
    {
        Console.Error.WriteLine("API mode needs --api <url> and --workflow <id>.");
        return 2;
    }

    // The credential comes from configuration, never argv: a secret in the process list is a secret leaked.
    var apiKey = Environment.GetEnvironmentVariable("TINYTOOLS_API_KEY");

    using var client = new HttpClient { BaseAddress = new Uri(baseUrl) };

    if (!string.IsNullOrWhiteSpace(apiKey))
        client.DefaultRequestHeaders.Add("X-Api-Key", apiKey);

    try
    {
        var workflowResponse = await client.GetAsync($"/api/workflows/{id}");
        if (!workflowResponse.IsSuccessStatusCode)
        {
            Console.Error.WriteLine($"The workflow {id} could not be read: {(int)workflowResponse.StatusCode}.");
            return 3;
        }

        var envelope = await workflowResponse.Content.ReadFromJsonAsync<WorkflowEnvelope>()
            ?? throw new InvalidOperationException("The server returned no workflow.");

        var resolved = versionId ?? envelope.DefaultVersionId;

        if (resolved is not { } chosen)
        {
            Console.Error.WriteLine($"The workflow {id} has no default version; pass --version.");
            return 3;
        }

        // Printed before execution: after a failure, "which version ran" is the first question asked.
        Console.WriteLine($"workflow {envelope.Id} version {chosen}");

        var versionResponse = await client.GetAsync($"/api/workflows/{id}/versions/{chosen}");
        if (!versionResponse.IsSuccessStatusCode)
        {
            Console.Error.WriteLine($"The version {chosen} could not be read: {(int)versionResponse.StatusCode}.");
            return 3;
        }

        var version = await versionResponse.Content.ReadFromJsonAsync<WorkflowVersionEnvelope>()
            ?? throw new InvalidOperationException("The server returned no version.");

        var definition = JsonSerializer.Deserialize<WorkflowDefinition>(
            version.Definition,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException("The stored definition is not a workflow.");

        // A step pins a template as tpl-…@number. The API that served the workflow also
        // serves that version's content, so a run needs no template checkout: fetch each
        // pinned template once and point the step at the local file.
        var templateCache = Path.Combine(Path.GetTempPath(), "tinytools", "api-templates", id.ToString("N"));
        var fetched = 0;
        foreach (var step in definition.Steps)
        {
            if (!string.Equals(step.Type, "template", StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(step.Template))
                continue;

            var reference = step.Template;
            var at = reference.LastIndexOf('@');
            if (!reference.StartsWith("tpl-", StringComparison.OrdinalIgnoreCase) || at <= 4)
                continue;
            if (!int.TryParse(reference[(at + 1)..], out _))
                continue;

            var templateId = reference[..at];
            var number = reference[(at + 1)..];
            var content = await client.GetStringAsync($"/api/templates/{templateId}/versions/{number}/content");
            Directory.CreateDirectory(templateCache);
            var fileName = templateId + "@" + number + ".tt";
            await File.WriteAllTextAsync(Path.Combine(templateCache, fileName), content);
            step.Template = fileName;
            fetched++;
        }

        object? model = modelFile is null
            ? null
            : ToModel(JsonSerializer.Deserialize<JsonElement>(await File.ReadAllTextAsync(modelFile)));

        var runner = new WorkflowRunner();
        var result = await runner.RunAsync(
            definition,
            root,
            model,
            (step, stepRoot, cancellationToken) => WorkflowCommandExecutor.RunAsync(step, stepRoot, cancellationToken),
            // The template root is where the caller's templates live, not where output is written: a workflow
            // fetched from the API names templates that exist on this machine, and --root only says where its
            // output goes.
            templateRootDirectory: fetched > 0 ? templateCache : templateRoot);

        foreach (var step in result.Steps)
            Console.WriteLine($"{(step.Changed ? "changed" : "unchanged"),-9} {step.Id ?? step.Type}: {step.Message}");

        return result.Steps.Any(step => !step.Changed && step.Message?.Contains("refus", StringComparison.OrdinalIgnoreCase) == true) ? 1 : 0;
    }
    catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException)
    {
        Console.Error.WriteLine(exception.Message);
        return 3;
    }
}



/// <summary>
/// The tool's own version, including the source revision the build stamps.
///
/// Read from the assembly rather than a constant, so it cannot drift from the package that was installed.
/// </summary>
static string ToolVersion()
{
    var assembly = typeof(TinyTemplateEngine).Assembly;
    var informational = assembly.GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()
        ?.InformationalVersion;

    if (!string.IsNullOrWhiteSpace(informational)) return informational;

    return assembly.GetName().Version?.ToString() ?? "unknown";
}

static object? ToModel(JsonElement value) => value.ValueKind switch
{
    JsonValueKind.Object => value.EnumerateObject().ToDictionary(property => property.Name, property => ToModel(property.Value), StringComparer.OrdinalIgnoreCase),
    JsonValueKind.Array => value.EnumerateArray().Select(ToModel).ToList(),
    JsonValueKind.String => value.GetString(),
    JsonValueKind.Number when value.TryGetInt64(out var integer) => integer,
    JsonValueKind.Number => value.GetDouble(),
    JsonValueKind.True => true,
    JsonValueKind.False => false,
    _ => null
};

static int RunTest(string[] args)
{
    var directory = Directory.GetCurrentDirectory();
    var approve = false;
    for (var i = 1; i < args.Length; i++)
    {
        if (args[i] == "--approve") approve = true;
        else if (!args[i].StartsWith("--", StringComparison.Ordinal)) directory = args[i];
    }

    var cases = TemplateSnapshotRunner.Discover(directory);
    if (cases.Count == 0)
    {
        Console.Error.WriteLine($"No .tmpl cases found in '{directory}'.");
        return 2;
    }

    var results = new TemplateSnapshotRunner().Run(cases, approve);
    foreach (var result in results)
    {
        Console.WriteLine($"{(result.Ok ? "ok" : "failed"),-7} {result.Case.Name}: {result.Message}");
        if (!result.Ok && result.Diff.Length > 0) Console.WriteLine(result.Diff);
    }

    return results.All(result => result.Ok) ? 0 : 1;
}

static int RunRender(string[] args)
{
    var templates = new List<string>();
    string? model = null;
    string? output = null;
    string? outDir = null;
    var root = Directory.GetCurrentDirectory();
    // Refuse an interpolation path that does not resolve. `--lenient` restores the old substitution, which is the
    // documented opt-out for a template that wants a missing value to render as nothing.
    var strict = true;

    for (var i = 1; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "--model" when i + 1 < args.Length: model = args[++i]; break;
            case "--output" when i + 1 < args.Length: output = args[++i]; break;
            case "--out-dir" when i + 1 < args.Length: outDir = args[++i]; break;
            case "--root" when i + 1 < args.Length: root = args[++i]; break;
            case "--strict": strict = true; break;
            case "--lenient": strict = false; break;
            default: templates.Add(args[i]); break;
        }
    }

    if (templates.Count == 0 || (output is null && outDir is null))
    {
        Console.Error.WriteLine("render needs at least one template and --output or --out-dir.");
        return 2;
    }

    var renderer = new TemplateFileRenderer();
    var failures = 0;
    try
    {
        foreach (var template in templates)
        {
            var destination = output ?? Path.Combine(outDir!, Path.GetFileNameWithoutExtension(template) + ".txt");

            // `-` means "the piped input": a pipeline has no path, so the text is read from stdin and the label `-`
            // is what appears in the result and in any refusal.
            var result = template == "-"
                ? renderer.RenderText(Console.In.ReadToEnd(), "-", model, destination, root, strict)
                : renderer.Render(template, model, destination, root, strict);

            Console.WriteLine($"{(result.Success ? "rendered" : "failed"),-9} {template}: {result.Message}");
            if (!result.Success) failures++;
        }
    }
    catch (InvalidOperationException error)
    {
        Console.Error.WriteLine(error.Message);
        return 3;
    }

    return failures == 0 ? 0 : 1;
}

static async Task<int> RunWatch(string[] args)
{
    var templates = new List<string>();
    string? model = null;
    string? output = null;
    string? outDir = null;
    var root = Directory.GetCurrentDirectory();

    for (var i = 1; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "--model" when i + 1 < args.Length: model = args[++i]; break;
            case "--output" when i + 1 < args.Length: output = args[++i]; break;
            case "--out-dir" when i + 1 < args.Length: outDir = args[++i]; break;
            case "--root" when i + 1 < args.Length: root = args[++i]; break;
            default: templates.Add(args[i]); break;
        }
    }

    if (templates.Count == 0)
    {
        Console.Error.WriteLine("watch needs at least one template.");
        return 2;
    }

    var renderer = new TemplateFileRenderer();
    var relevant = templates.Concat(model is null ? [] : new[] { model }).ToList();
    using var cancellation = new CancellationTokenSource();
    Console.CancelKeyPress += (_, eventArgs) => { eventArgs.Cancel = true; cancellation.Cancel(); };

    void RenderAll(IReadOnlyList<string> changed)
    {
        foreach (var template in templates)
        {
            var destination = output ?? Path.Combine(outDir ?? root, Path.GetFileNameWithoutExtension(template) + ".txt");
            var result = renderer.Render(template, model, destination, root);
            Console.WriteLine($"{(result.Success ? "rendered" : "failed"),-9} {template}: {result.Message}");
        }
    }

    RenderAll(relevant);
    Console.WriteLine($"watching {string.Join(", ", relevant)}; press Ctrl+C to stop.");
    var watcher = new TemplateWatcher(relevant, RenderAll);
    try
    {
        await watcher.RunAsync(cancellation.Token);
    }
    catch (OperationCanceledException)
    {
        // Ctrl+C is the documented shutdown path.
    }

    return 0;
}


/// <summary>What the workflow list and detail routes return, as the CLI reads it.</summary>
internal sealed record WorkflowEnvelope(Guid Id, string Name, Guid? DefaultVersionId);
/// <summary>One version's payload.</summary>
internal sealed record WorkflowVersionEnvelope(Guid Id, Guid WorkflowId, string Name, string Definition);
