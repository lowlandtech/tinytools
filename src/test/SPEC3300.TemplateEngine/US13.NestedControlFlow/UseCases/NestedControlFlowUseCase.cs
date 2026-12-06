#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3300.TemplateEngine.US13.NestedControlFlow.UseCases;

/// <summary>
/// Renders the nested shapes, in both the newline and literal-break forms.
///
/// The literal-break form is the one the evidence came from: a template body stored as JSON has `\n` as two
/// characters, so the engine sees one long line. Recording the produced text (not just a boolean) is what lets a
/// fact assert that no directive survived into the output.
/// </summary>
public sealed class NestedControlFlowUseCase
{
    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public NestedControlFlowUseCase()
    {
        var engine = new TinyTemplateEngine();
        var context = new ExecutionContext();

        context.Set("Tables", new[]
        {
            new
            {
                name = "Users",
                columns = new[] { new { name = "Id" }, new { name = "Email" } },
            },
            new
            {
                name = "Orders",
                columns = new[] { new { name = "Total" } },
            },
        });

        // ── an inner loop over its own collection ───────────────────────────────
        var nested = Render(engine, context,
            "@foreach (var t in Context.Tables) {\nnew(\"${t.name}\", new[] {\n@foreach (var c in t.columns) {\n\"${c.name}\",\n}\n}),\n}");

        Results["NestedOutput"] = nested;
        Results["InnerIterated"] = nested.Contains("\"Id\"", StringComparison.Ordinal)
            && nested.Contains("\"Email\"", StringComparison.Ordinal)
            && nested.Contains("\"Total\"", StringComparison.Ordinal);

        Results["NoDirectiveText"] = !nested.Contains("@foreach", StringComparison.Ordinal);
        Results["ThreeLevels"] = ThreeLevels(engine, context);

        // ── an @if inside a loop ────────────────────────────────────────────────
        var filtered = Render(engine, context,
            "@foreach (var c in Context.Tables) {\n@if (c.name == \"Users\") {\nkey ${c.name}\n}\n}");
        Results["IfFiltered"] = filtered.Contains("key Users", StringComparison.Ordinal)
            && !filtered.Contains("key Orders", StringComparison.Ordinal);

        // ── the shape the evidence came from: breaks as literal backslash-n ─────
        // Breaks as literal backslash-n, quotes as they would arrive in a JSON body.
        var literal = Render(engine, context,
            "@foreach (var t in Context.Tables) {\\nnew(\"${t.name}\", new[] {\\n@foreach (var c in t.columns) {\\n\"${c.name}\",\\n}\\n}),\\n}");
        Results["LiteralBreaks"] = literal.Contains("\"Users\"", StringComparison.Ordinal)
            && !literal.Contains("@foreach", StringComparison.Ordinal);
    }

    private static bool ThreeLevels(TinyTemplateEngine engine, ExecutionContext context)
    {
        context.Set("Schemas", new[]
        {
            new
            {
                name = "public",
                tables = new[]
                {
                    new { name = "Users", columns = new[] { new { name = "Id" } } },
                },
            },
        });

        var rendered = Render(engine, context,
            "@foreach (var s in Context.Schemas) {\nschema ${s.name}\n@foreach (var t in s.tables) {\ntable ${t.name}\n@foreach (var c in t.columns) {\ncolumn ${c.name}\n}\n}\n}");

        return rendered.Contains("schema public", StringComparison.Ordinal)
            && rendered.Contains("table Users", StringComparison.Ordinal)
            && rendered.Contains("column Id", StringComparison.Ordinal)
            && !rendered.Contains("@foreach", StringComparison.Ordinal);
    }

    private static string Render(TinyTemplateEngine engine, ExecutionContext context, string template)
    {
        try
        {
            return engine.Render(template, context);
        }
        catch (TemplateResolutionException error)
        {
            return $"<refused {error.Code}>";
        }
        catch (InvalidOperationException)
        {
            return "<refused>";
        }
    }
}

#endif
