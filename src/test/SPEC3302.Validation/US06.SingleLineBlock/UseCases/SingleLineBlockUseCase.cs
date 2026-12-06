#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3302.Validation.US06.SingleLineBlock.UseCases;

/// <summary>
/// Renders the one-line and multi-line forms of the same template and compares them.
///
/// The comparison is the assertion: the filed defect was that formatting changed the result, so equal output is the
/// only thing that proves an author no longer has to care which form they write.
/// </summary>
public sealed class SingleLineBlockUseCase : IDisposable
{
    private readonly string work = Path.Combine(Path.GetTempPath(), $"tinytools-oneline-{Guid.NewGuid():N}");
    private bool captured;

    public SingleLineBlockUseCase()
    {
        Directory.CreateDirectory(work);
        Capture();
    }

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    private void Capture()
    {
        if (captured) return;
        captured = true;

        var model = Path.Combine(work, "model.json");
        File.WriteAllText(model, """{"tables":[{"name":"Customer"},{"name":"Order"}],"Items":["A","B"],"Flag":true}""");

        var renderer = new TemplateFileRenderer();

        // ── the filed defect ────────────────────────────────────────────────────
        var oneLine = Render(renderer, model, "one", "@foreach (var t in Context.Model.tables) {<t>${t.name}</t>}");
        Results["OneLineOutput"] = oneLine;

        var multiLine = Render(renderer, model, "multi",
            "@foreach (var t in Context.Model.tables) {\n<t>${t.name}</t>\n}");

        Results["FormsAgree"] = oneLine.Length > 0 && oneLine == multiLine;

        // ── a one-line @if ─────────────────────────────────────────────────────
        Results["OneLineIf"] = Render(renderer, model, "if", "@if (Context.Model.Flag) {yes}");

        // ── a one-line block that cannot be parsed still refuses ───────────────
        var unparsable = Path.Combine(work, "unparsable.tpl");
        var unparsableOut = Path.Combine(work, "unparsable.txt");
        File.WriteAllText(unparsable, "@foreach (var t in Context.Model.tables) {<t>${t.name}</t>");

        var refused = renderer.Render(unparsable, model, unparsableOut, work);
        Results["UnparsableFailed"] = !refused.Success && !File.Exists(unparsableOut);

        // ── a brace inside a string literal is content, not a delimiter ────────
        var brace = Render(renderer, model, "brace",
            "@foreach (var i in Context.Model.Items) {\nlog(\"a { b }\");\n}");
        Results["BraceInString"] = brace.Contains("a { b }", StringComparison.Ordinal)
            && !brace.Contains("@foreach", StringComparison.Ordinal);

        // ── nesting is unchanged ───────────────────────────────────────────────
        var nested = Render(renderer, model, "nested",
            "@foreach (var t in Context.Model.tables) {\n@foreach (var c in Context.Model.Items) {\n<c>${c}</c>\n}\n}");
        Results["Nested"] = nested.Contains("<c>A</c>", StringComparison.Ordinal)
            && nested.Contains("<c>B</c>", StringComparison.Ordinal)
            && !nested.Contains('}', StringComparison.Ordinal);
    }

    private string Render(TemplateFileRenderer renderer, string model, string name, string template)
    {
        var source = Path.Combine(work, $"{name}.tpl");
        var output = Path.Combine(work, $"{name}.txt");
        File.WriteAllText(source, template);

        var result = renderer.Render(source, model, output, work);

        return result.Success && File.Exists(output) ? File.ReadAllText(output) : string.Empty;
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(work)) Directory.Delete(work, recursive: true);
        }
        catch (IOException)
        {
            // A locked temp file on a slow runner is not worth failing a test over.
        }
    }
}

#endif
