#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Frontend.Features.Templates;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle.UseCases;

/// <summary>
/// Captures the states that decide whether Save is enabled, so the facts can assert one each.
/// </summary>
public sealed class SaveEnabledUseCase
{
    private bool captured;

    public Dictionary<string, TemplateState> Cases { get; } = new(StringComparer.Ordinal);

    public void Capture()
    {
        lock (Cases)
        {
            if (captured) return;

            Cases["Load"] = new TemplateState();

            // Entering edit mode offers Save, so it must be enabled - nothing has been typed yet, which is the
            // state the user was stuck in.
            Cases["Editing"] = TemplateReducer.Reduce(new TemplateState(), new TemplateEnterEditing());

            Cases["Typed"] = TemplateReducer.Reduce(Cases["Editing"], new TemplateEditorChanged("content", "x"));

            // Validated content that is then edited: the case that used to disable Save with no way back.
            const string fingerprint = "abc";
            var validated = new TemplateState { ValidatedFingerprint = fingerprint };
            Cases["EditedAfterValidation"] = TemplateReducer.Reduce(validated, new TemplateEditorChanged("text", "y"));

            // While saving, Save is disabled so a second press cannot race the first.
            Cases["Saving"] = Cases["Typed"] with { IsSaving = true };

            captured = true;
        }
    }
}
#endif
