#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Frontend.Features.Templates;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle.UseCases;

/// <summary>
/// Captures the states the reported trap passed through, so each fact asserts one result.
/// </summary>
public sealed class EditingDirtyUseCase
{
    private bool captured;

    public Dictionary<string, TemplateState> Cases { get; } = new(StringComparer.Ordinal);

    public void Capture()
    {
        lock (Cases)
        {
            if (captured) return;

            Cases["Editing"] = TemplateReducer.Reduce(new TemplateState(), new TemplateEnterEditing());
            Cases["Typed"] = TemplateReducer.Reduce(new TemplateState(), new TemplateEditorChanged("content", "x"));
            Cases["Cancelled"] = TemplateReducer.Reduce(Cases["Editing"], new TemplateExitEditing());

            // The action that lied: what Edit used to dispatch.
            Cases["OldAction"] = TemplateReducer.Reduce(new TemplateState(), new TemplateMarkDirty());

            captured = true;
        }
    }
}
#endif
