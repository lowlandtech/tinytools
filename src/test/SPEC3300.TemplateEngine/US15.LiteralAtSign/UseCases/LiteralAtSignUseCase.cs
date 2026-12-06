#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3300.TemplateEngine.US15.LiteralAtSign.UseCases;

/// <summary>
/// Renders the escaping forms and the Razor sample, recording exact output strings.
///
/// The escape is `@@`: the form Razor itself uses, so a template author who already writes Razor needs no second
/// convention, and it reads as "one at sign" rather than as an encoding.
/// </summary>
public sealed class LiteralAtSignUseCase
{
    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public LiteralAtSignUseCase()
    {
        var engine = new TinyTemplateEngine();
        var context = new ExecutionContext();
        context.Set("Items", new[] { "A", "B" });

        // ── the escape itself ───────────────────────────────────────────────────
        Results["Escaped"] = Render(engine, context, "a@@b");

        // ── before a directive keyword, and before an identifier ────────────────
        Results["BeforeDirective"] = Render(engine, context, "@@foreach (var x in y) { }");
        Results["BeforeIdentifier"] = Render(engine, context, "@@page \"/x\"");

        // ── an unescaped directive must be unaffected ───────────────────────────
        var executed = Render(engine, context, "@foreach (var i in Context.Items) {\n${i}\n}");
        Results["DirectiveUnchanged"] = executed.Contains('A')
            && executed.Contains('B')
            && !executed.Contains("@foreach", StringComparison.Ordinal);

        // ── the reason this exists: a Razor page can be produced ────────────────
        var razor = Render(engine, context,
            "@@page \"/items\"\n@@code {\n  private int Count = ${Context.Items.Length};\n}\n@foreach (var i in Context.Items) {\n  <p>@@i</p>\n}\n");
        Results["RazorSample"] = razor.Contains("@page", StringComparison.Ordinal)
            && razor.Contains("@code", StringComparison.Ordinal)
            && razor.Contains("Count = ", StringComparison.Ordinal)
            && razor.Contains("<p>@i</p>", StringComparison.Ordinal)
            && !razor.Contains("@@", StringComparison.Ordinal);
    }

    private static string Render(TinyTemplateEngine engine, ExecutionContext context, string template)
    {
        try
        {
            return engine.Render(template, context);
        }
        catch (InvalidOperationException)
        {
            return "<refused>";
        }
    }
}

#endif
