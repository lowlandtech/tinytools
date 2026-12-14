namespace LowlandTech.TinyTools.Rendering;

/// <summary>The outcome of rendering one template input.</summary>
public sealed record TemplateRenderResult(string Input, bool Success, string Message, string? OutputPath = null);

/// <summary>
/// Renders template files against JSON models and writes the output only after a complete
/// render exists, so a failure can never leave a partial file behind.
///
/// The contract the CLI exposes:
/// <list type="bullet">
/// <item>Every output path must stay inside the workspace root; anything else is a named refusal.</item>
/// <item>A malformed template or model fails with the input named and the existing output untouched.</item>
/// <item>A batch reports one result per input in the order given and does not stop at the first
/// failure, so a caller sees every problem in one run.</item>
/// </list>
/// </summary>
public sealed class TemplateFileRenderer(TinyTemplateEngine? engine = null)
{
    private readonly TinyTemplateEngine _engine = engine ?? new TinyTemplateEngine();

    /// <summary>Renders one template file to <paramref name="outputPath"/>.</summary>
    /// <param name="strict">
    /// When true, every <c>${...}</c> token is validated before any output is written, so a typo
    /// fails with its own line and column instead of rendering an empty string. This is what made
    /// the removed MSBuild target trustworthy, so it is exposed here rather than lost with it
    /// (SPEC3349): a build step must be able to refuse a broken template just as loudly.
    /// </param>
    public TemplateRenderResult Render(
        string templatePath,
        string? modelPath,
        string outputPath,
        string root,
        bool strict = true)
    {
        if (string.IsNullOrWhiteSpace(templatePath)) throw new ArgumentException("A template path is required.", nameof(templatePath));
        if (string.IsNullOrWhiteSpace(outputPath)) throw new ArgumentException("An output path is required.", nameof(outputPath));

        var fullOutput = ResolveInsideRoot(outputPath, root);

        string template;
        try
        {
            template = File.ReadAllText(templatePath);
        }
        catch (IOException error)
        {
            return new(templatePath, false, $"Could not read template '{templatePath}': {error.Message}");
        }

        object? model = null;
        if (!string.IsNullOrWhiteSpace(modelPath))
        {
            try
            {
                model = ToModel(System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(File.ReadAllText(modelPath)));
            }
            catch (System.Text.Json.JsonException error)
            {
                return new(templatePath, false, $"Model '{modelPath}' is not valid JSON: {error.Message}");
            }
            catch (IOException error)
            {
                return new(templatePath, false, $"Could not read model '{modelPath}': {error.Message}");
            }
        }

        string rendered;
        try
        {
            var context = new ExecutionContext { Model = model };
            // A model's top-level names are also context variables, so a template can name
            // `${Context.table.name}` just as a workflow loop binds `table` for the same template.
            if (model is IDictionary<string, object?> values)
            {
                foreach (var pair in values) context.Set(pair.Key, pair.Value);
            }
            var options = strict ? TemplateRenderOptions.Strict : TemplateRenderOptions.Lenient;
            rendered = _engine.Render(template, context, options);
        }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException)
        {
            // Named refusal: the input is identified and the previous output is untouched
            // because the file is only written after a complete render exists.
            return new(templatePath, false, Describe(error, templatePath));
        }

        var directory = Path.GetDirectoryName(fullOutput);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        File.WriteAllText(fullOutput, rendered);

        return new(templatePath, true, $"Rendered '{templatePath}' to '{outputPath}'.", outputPath);
    }

    /// <summary>
    /// Renders template text that did not come from a file, such as stdin.
    ///
    /// The text and its display name are separate because a pipeline has no path: the name is what appears in the
    /// result and in a refusal, and `-` is the conventional label for "the piped input".
    /// </summary>
    public TemplateRenderResult RenderText(
        string template,
        string displayName,
        string? modelPath,
        string outputPath,
        string root,
        bool strict = true)
    {
        if (string.IsNullOrWhiteSpace(outputPath)) throw new ArgumentException("An output path is required.", nameof(outputPath));

        var fullOutput = ResolveInsideRoot(outputPath, root);

        object? model = null;
        if (!string.IsNullOrWhiteSpace(modelPath))
        {
            try
            {
                model = ToModel(System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(File.ReadAllText(modelPath)));
            }
            catch (System.Text.Json.JsonException error)
            {
                return new(displayName, false, $"Model '{modelPath}' is not valid JSON: {error.Message}");
            }
            catch (IOException error)
            {
                return new(displayName, false, $"Could not read model '{modelPath}': {error.Message}");
            }
        }

        return Write(template, displayName, model, outputPath, fullOutput, strict);
    }

    /// <summary>
    /// Renders, then writes only once a complete output exists. Shared by both entry points so a piped template and a
    /// file template cannot diverge in how a failure is reported.
    /// </summary>
    private TemplateRenderResult Write(
        string template,
        string displayName,
        object? model,
        string outputPath,
        string fullOutput,
        bool strict)
    {
        string rendered;
        try
        {
            var context = new ExecutionContext { Model = model };
            if (model is IDictionary<string, object?> values)
            {
                foreach (var pair in values) context.Set(pair.Key, pair.Value);
            }
            var options = strict ? TemplateRenderOptions.Strict : TemplateRenderOptions.Lenient;
            rendered = _engine.Render(template, context, options);
        }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException)
        {
            // Named refusal: the input is identified and the previous output is untouched
            // because the file is only written after a complete render exists.
            return new(displayName, false, Describe(error, displayName));
        }

        var directory = Path.GetDirectoryName(fullOutput);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        File.WriteAllText(fullOutput, rendered);

        return new(displayName, true, $"Rendered '{displayName}' to '{outputPath}'.", outputPath);
    }

    /// <summary>
    /// A refusal as a caller reads it: what failed, where, and the stable code.
    ///
    /// The line and code were properties of the exception and never reached the message, so a caller was told a
    /// render failed without being told where - which is exactly the "somewhere else" failure this release exists to
    /// remove.
    /// </summary>
    private static string Describe(Exception error, string displayName) =>
        error is TemplateResolutionException resolution
            ? $"Template '{displayName}' failed at line {resolution.Line}: {resolution.Message} ({resolution.Code})"
            : $"Template '{displayName}' failed: {error.Message}";

    /// <summary>
    /// Renders every input in order. A failing entry does not stop the batch; the caller
    /// decides the exit code from the results.
    /// </summary>
    public IReadOnlyList<TemplateRenderResult> RenderBatch(
        IEnumerable<(string Template, string? Model, string Output)> inputs,
        string root) =>
        inputs.Select(input => Render(input.Template, input.Model, input.Output, root)).ToList();

    private static object? ToModel(System.Text.Json.JsonElement value) => value.ValueKind switch
    {
        System.Text.Json.JsonValueKind.Object => value.EnumerateObject().ToDictionary(
            property => property.Name, property => ToModel(property.Value), StringComparer.OrdinalIgnoreCase),
        System.Text.Json.JsonValueKind.Array => value.EnumerateArray().Select(ToModel).ToList(),
        System.Text.Json.JsonValueKind.String => value.GetString(),
        System.Text.Json.JsonValueKind.Number => value.TryGetInt64(out var integer) ? integer : value.GetDouble(),
        System.Text.Json.JsonValueKind.True => true,
        System.Text.Json.JsonValueKind.False => false,
        _ => null,
    };

    /// <summary>Resolves an output path and refuses anything outside the workspace root.</summary>
    public static string ResolveInsideRoot(string path, string root)
    {
        var fullRoot = Path.GetFullPath(root);
        var fullPath = Path.GetFullPath(Path.Combine(fullRoot, path));
        var inside = string.Equals(fullPath, fullRoot, StringComparison.OrdinalIgnoreCase)
                     || fullPath.StartsWith(fullRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        if (!inside)
        {
            throw new InvalidOperationException($"Output path escapes the workspace root: {path}");
        }

        return fullPath;
    }
}
