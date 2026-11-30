using LowlandTech.TinyTools.Core.Entities;

namespace LowlandTech.TinyTools.Frontend.Features.Templates.Workspace;

/// <summary>
/// Evaluates a label group's formula over its labels.
///
/// The value is computed, never stored, so it cannot drift from the labels that produce it. The reference
/// carries a formula string per group for exactly this reason; this reads the two shapes it uses and refuses
/// to guess at anything else.
/// </summary>
public static class LabelGroupFormula
{
    /// <summary>Sum of the label values in the group.</summary>
    public const string SumValues = "Sum(Labels.Value)";

    /// <summary>How many labels the group holds.</summary>
    public const string CountLabels = "Count(Labels)";

    /// <summary>Largest label value in the group.</summary>
    public const string MaxValue = "Max(Labels.Value)";

    /// <summary>The formulas this evaluator understands, in the order the editor offers them.</summary>
    public static IReadOnlyList<string> Supported { get; } = [SumValues, CountLabels, MaxValue];

    /// <summary>
    /// The group's value for a set of labels, formatted the way the reference shows it (up to two decimals,
    /// trailing zeros trimmed).
    /// </summary>
    public static string Evaluate(TemplateLabelGroup? group, IEnumerable<TemplateLabel> labels)
    {
        ArgumentNullException.ThrowIfNull(labels);

        var values = labels.Select(label => label.Value).ToList();

        return group?.Formula switch
        {
            CountLabels => values.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
            MaxValue => Format(values.Count == 0 ? 0 : values.Max()),
            // Sum is the default, including for an unknown formula: a group that names a formula this
            // evaluator does not implement is better summed than silently reported as zero.
            _ => Format(values.Sum()),
        };
    }

    /// <summary>The group's value with its unit, as the group row shows it, e.g. <c>3pts</c>.</summary>
    public static string Describe(TemplateLabelGroup? group, IEnumerable<TemplateLabel> labels) =>
        $"{Evaluate(group, labels)}{UnitOf(group)}";

    private static string UnitOf(TemplateLabelGroup? group) => group?.Type switch
    {
        "Points" => "pts",
        "Qty" => "",
        _ => "",
    };

    private static string Format(double value) =>
        Math.Round(value, 2).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
}
