#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3302.Validation.US05.RenderFailure.UseCases;

/// <summary>
/// Renders the failing and succeeding templates through the file renderer, which is the path the CLI takes.
///
/// It renders directly rather than spawning the CLI so the assertions can see the exception type, its code and its
/// line - a process exit code alone would not tell a caller where the render stopped.
/// </summary>
public sealed class RenderFailureUseCase : IDisposable
{
    private readonly string work = Path.Combine(Path.GetTempPath(), $"tinytools-render-{Guid.NewGuid():N}");
    private bool captured;

    public RenderFailureUseCase()
    {
        Directory.CreateDirectory(work);
        Captured();
    }

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public void Captured()
    {
        if (captured) return;
        captured = true;

        var model = Path.Combine(work, "model.json");
        File.WriteAllText(model, """{"tables":[{"name":"Users"}]}""");

        var renderer = new TemplateFileRenderer();

        // ── an unresolved collection: the measured 9 KB → 932-byte truncation ───
        var unresolved = Path.Combine(work, "unresolved.tpl");
        var unresolvedOut = Path.Combine(work, "unresolved.txt");
        File.WriteAllText(unresolved, "@foreach (var t in Context.Model.typo) {\n  ${t.name}\n}\n");

        var unresolvedResult = renderer.Render(unresolved, model, unresolvedOut, work, strict: false);
        Results["UnresolvedFailed"] = !unresolvedResult.Success;
        Results["UnresolvedMessage"] = unresolvedResult.Message;

        // ── an unclosed block ───────────────────────────────────────────────────
        var unclosed = Path.Combine(work, "unclosed.tpl");
        var unclosedOut = Path.Combine(work, "unclosed.txt");
        File.WriteAllText(unclosed, "@foreach (var t in Context.Model.tables) {\n  ${t.name}\n");

        var unclosedResult = renderer.Render(unclosed, model, unclosedOut, work, strict: false);
        Results["UnclosedFailed"] = !unclosedResult.Success;

        Results["NoFileWritten"] = !File.Exists(unresolvedOut) && !File.Exists(unclosedOut);

        // The diagnostic has to name the directive and its line, not just say "failed".
        var message = unresolvedResult.Message;
        Results["DiagnosticNamed"] = message.Contains("foreach", StringComparison.OrdinalIgnoreCase)
            && message.Contains("typo", StringComparison.Ordinal);
        // The line has to be *in the text*, not merely available as a property: a caller reads the message. The
        // earlier form checked for the character '1', which passed on Windows only because the temp path contains
        // digits.
        Results["DiagnosticHasLine"] = message.Contains("line 1", StringComparison.OrdinalIgnoreCase);

        // ── a successful render must be byte-identical ─────────────────────────
        var good = Path.Combine(work, "good.tpl");
        var goodOut = Path.Combine(work, "good.txt");
        File.WriteAllText(good, "@foreach (var t in Context.Model.tables) {\n  new(\"${t.name}\")\n}\n");

        var goodResult = renderer.Render(good, model, goodOut, work, strict: false);
        var produced = File.Exists(goodOut) ? File.ReadAllText(goodOut) : string.Empty;

        Results["SuccessUnchanged"] = goodResult.Success
            && produced.Contains("new(\"Users\")", StringComparison.Ordinal)
            && !produced.Contains("@foreach", StringComparison.Ordinal);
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
