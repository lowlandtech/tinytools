#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3302.Validation.US06.MissingPath.UseCases;

/// <summary>
/// Renders through the file renderer, which is what a consumer invokes and what writes a file.
///
/// Three cases: a path that does not exist, a path that exists with an empty value, and the documented opt-out. The
/// middle one is the reason the rule cannot simply be "throw on empty".
/// </summary>
public sealed class MissingPathUseCase : IDisposable
{
    private readonly string work = Path.Combine(Path.GetTempPath(), $"tinytools-missing-{Guid.NewGuid():N}");
    private bool captured;

    public MissingPathUseCase()
    {
        Directory.CreateDirectory(work);
        Capture();
    }

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    private void Capture()
    {
        if (captured) return;
        captured = true;

        var emptyModel = Path.Combine(work, "empty.json");
        var namedModel = Path.Combine(work, "named.json");
        File.WriteAllText(emptyModel, "{}");
        File.WriteAllText(namedModel, """{"Name":""}""");

        var renderer = new TemplateFileRenderer();

        // ── a path that does not exist ──────────────────────────────────────────
        var missing = Path.Combine(work, "missing.tpl");
        var missingOut = Path.Combine(work, "missing.txt");
        File.WriteAllText(missing, "before ${Context.Model.missing.path} after");

        var missingResult = renderer.Render(missing, emptyModel, missingOut, work);
        Results["MissingFailed"] = !missingResult.Success;
        Results["NamedPath"] = missingResult.Message.Contains("missing.path", StringComparison.Ordinal);
        Results["NoFileWritten"] = !File.Exists(missingOut);

        // ── a path that exists and is empty: a successful substitution ──────────
        var empty = Path.Combine(work, "empty.tpl");
        var emptyOut = Path.Combine(work, "empty.txt");
        File.WriteAllText(empty, "before [${Context.Model.Name}] after");

        var emptyResult = renderer.Render(empty, namedModel, emptyOut, work);
        Results["EmptyOutput"] = emptyResult.Success && File.Exists(emptyOut)
            ? File.ReadAllText(emptyOut)
            : string.Empty;

        // ── the documented opt-out ─────────────────────────────────────────────
        var lenientOut = Path.Combine(work, "lenient.txt");
        var lenientResult = renderer.Render(missing, emptyModel, lenientOut, work, strict: false);
        Results["LenientSubstituted"] = lenientResult.Success
            && File.Exists(lenientOut)
            && File.ReadAllText(lenientOut) == "before  after";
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
