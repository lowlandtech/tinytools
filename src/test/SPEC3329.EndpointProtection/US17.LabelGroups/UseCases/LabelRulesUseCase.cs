#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Core.Entities;
using LowlandTech.TinyTools.Frontend.Features.Templates.Workspace;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

/// <summary>
/// Captured results for the label-rule scenario.
///
/// This is the xUnit class fixture, not a field of the scenario: xUnit constructs the scenario once per
/// fact, so only a fixture-scoped instance lets the Given/When steps run once and every fact read the same
/// captured value.
/// </summary>
public sealed class LabelRulesUseCase
{
    private bool executed;

    public Dictionary<string, object?> Cases { get; } = new(StringComparer.Ordinal);

    public void RunOnce(Action given, Action when)
    {
        lock (Cases)
        {
            if (executed) return;
            given();
            when();
            executed = true;
        }
    }

    public static readonly Guid GroupId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static TemplateLabelGroup Group(bool exclusive = false, string formula = LabelGroupFormula.SumValues) =>
        new() { Id = GroupId, Name = "Points", Type = "Points", Exclusive = exclusive, Formula = formula };

    public static TemplateLabel Label(string title, double value, bool isDefault = false) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Value = value,
            IsDefault = isDefault,
            GroupId = GroupId,
        };
}
#endif
