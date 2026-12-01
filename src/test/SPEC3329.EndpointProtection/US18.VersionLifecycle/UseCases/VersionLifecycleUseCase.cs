#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Core.Entities;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle.UseCases;

/// <summary>
/// Captures every lifecycle transition and action set once, so the scenario's facts can each assert one result.
///
/// This is the xUnit class fixture rather than a field of the scenario: xUnit builds the scenario per fact, and only
/// a fixture-scoped instance lets the Given run once and every fact read the same captured values.
/// </summary>
public sealed class VersionLifecycleUseCase
{
    private bool captured;

    public Dictionary<string, object> Cases { get; } = new(StringComparer.Ordinal);

    public void Capture()
    {
        lock (Cases)
        {
            if (captured) return;

            Cases["LoadWithoutHash"] = TemplateVersionLifecycle.OnLoad(new TemplateVersion());
            Cases["LoadWithHash"] = TemplateVersionLifecycle.OnLoad(new TemplateVersion { Hash = "abc123" });
            Cases["Changed"] = TemplateVersionLifecycle.OnContentChanged();
            Cases["Saved"] = TemplateVersionLifecycle.OnSaved();
            Cases["Validated"] = TemplateVersionLifecycle.OnValidated(true);
            Cases["Failed"] = TemplateVersionLifecycle.OnValidated(false);
            Cases["Cancelled"] = TemplateVersionLifecycle.OnCancelled();

            Cases["NewActions"] = TemplateVersionLifecycle.ActionsFor(TemplateVersionState.New);
            Cases["EditingActions"] = TemplateVersionLifecycle.ActionsFor(TemplateVersionState.Editing);
            Cases["SavedActions"] = TemplateVersionLifecycle.ActionsFor(TemplateVersionState.Saved);
            Cases["ValidActions"] = TemplateVersionLifecycle.ActionsFor(TemplateVersionState.Valid);

            captured = true;
        }
    }
}
#endif
