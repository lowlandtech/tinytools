#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3300.TemplateEngine.US14.LoopExpressions.UseCases;

/// <summary>
/// Renders the expression forms the filed evidence used, and records which ones the engine accepts.
///
/// It renders through the engine directly so a refusal is visible as an exception type, and records the produced
/// text so a fact can assert the exact output rather than "contains some names".
/// </summary>
public sealed class LoopExpressionUseCase
{
    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public LoopExpressionUseCase()
    {
        var engine = new TinyTemplateEngine();
        var context = new ExecutionContext();

        context.Set("Columns", new[]
        {
            new { name = "Id" },
            new { name = "Email" },
            new { name = "Name" },
        });

        context.Set("People", new[]
        {
            new { name = "Zoe" },
            new { name = "Ada" },
            new { name = "Bob" },
        });

        // ── Where filters ───────────────────────────────────────────────────────
        Results["WhereOutput"] = Render(
            engine, context,
            "@foreach (var column in Context.Columns.Where(column => column.name != \"Id\")) {\n${column.name};\n}");

        // ── OrderBy orders ──────────────────────────────────────────────────────
        Results["OrderByOutput"] = Render(
            engine, context,
            "@foreach (var person in Context.People.OrderBy(person => person.name)) {\n${person.name};\n}");

        // ── an expression that resolves to nothing is a refusal ─────────────────
        // Deliberately NOT set: the key must be absent for this to be a refusal. A key present with a null value
        // is a legitimate empty result, which UAC27 of the control-flow suite pins.
        Results["NullFailed"] = Fails(
            engine, context,
            "@foreach (var c in Context.Missing.Where(c => c.name != \"Id\")) {\n${c.name}\n}");

        // ── a malformed expression is a refusal that names the line ─────────────
        Results["InvalidNamedLine"] = FailsNamingLine(
            engine, context,
            "@foreach (var c in Context.Columns.Where(c => )) {\n${c.name}\n}");

        // ── no directive text may reach the output ──────────────────────────────
        // Written to files so a fact run can be inspected without the test runner wrapping the text.
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "u14-where.txt"), Results["WhereOutput"]?.ToString() ?? "");
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "u14-orderby.txt"), Results["OrderByOutput"]?.ToString() ?? "");

        var produced = Results["WhereOutput"] as string ?? string.Empty;
        Results["VerbatimLeaked"] = produced.Contains("@foreach", StringComparison.Ordinal)
            || produced.Contains("=>", StringComparison.Ordinal);
    }

    private static string Render(TinyTemplateEngine engine, ExecutionContext context, string template)
    {
        try
        {
            return engine.Render(template, context);
        }
        catch (TemplateResolutionException)
        {
            return "<refused>";
        }
        catch (InvalidOperationException)
        {
            return "<refused>";
        }
    }

    private static bool Fails(TinyTemplateEngine engine, ExecutionContext context, string template)
    {
        try
        {
            engine.Render(template, context);
            return false;
        }
        catch (TemplateResolutionException)
        {
            return true;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    private static bool FailsNamingLine(TinyTemplateEngine engine, ExecutionContext context, string template)
    {
        try
        {
            engine.Render(template, context);
            return false;
        }
        catch (TemplateResolutionException error)
        {
            return error.Line > 0 && !string.IsNullOrWhiteSpace(error.Message);
        }
        catch (InvalidOperationException)
        {
            // A non-diagnostic exception still fails, but it does not name a line, so it does not satisfy the fact.
            return false;
        }
    }
}

#endif
