using LowlandTech.TinyTools.Core.Entities;

namespace LowlandTech.TinyTools.Frontend.Features.Templates.Workspace;

/// <summary>
/// The label rules the reference enforces while a set is being built, rather than after a write fails.
/// </summary>
public static class LabelSelection
{
    /// <summary>
    /// Applies a label to a template's set, honouring exclusivity.
    ///
    /// Picking a second label from an exclusive group <b>replaces</b> the first. The reference says why: the
    /// alternative is to build a set the store then refuses, and showing an error for an action a user clearly
    /// intended is worse than doing what they meant.
    /// </summary>
    public static IReadOnlyList<TemplateLabel> Toggle(
        IReadOnlyList<TemplateLabel> current,
        TemplateLabel label,
        IReadOnlyList<TemplateLabelGroup> groups)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(groups);

        // Removing an applied label is the same control, so the toggle handles both directions.
        if (current.Any(existing => existing.Id == label.Id))
            return [.. current.Where(existing => existing.Id != label.Id)];

        var exclusive = groups.FirstOrDefault(group => group.Id == label.GroupId)?.Exclusive == true;

        if (!exclusive) return [.. current, label];

        // Replace anything already applied from the same exclusive group.
        return
        [
            .. current.Where(existing => existing.GroupId != label.GroupId),
            label,
        ];
    }

    /// <summary>
    /// The label that stands in when a template carries none from a group: its default.
    ///
    /// A default applies only when nothing else from the group does, which is why this is a separate
    /// resolution rather than an implicit addition.
    /// </summary>
    public static TemplateLabel? DefaultFor(
        TemplateLabelGroup group, IReadOnlyList<TemplateLabel> catalogue)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(catalogue);

        return catalogue.FirstOrDefault(label => label.GroupId == group.Id && label.IsDefault);
    }

    /// <summary>The effective set: applied labels, with a default substituted where a group has none.</summary>
    public static IReadOnlyList<TemplateLabel> Effective(
        IReadOnlyList<TemplateLabel> applied,
        IReadOnlyList<TemplateLabel> catalogue,
        IReadOnlyList<TemplateLabelGroup> groups)
    {
        ArgumentNullException.ThrowIfNull(applied);
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(groups);

        var result = new List<TemplateLabel>(applied);

        foreach (var group in groups)
        {
            if (result.Any(label => label.GroupId == group.Id)) continue;

            if (DefaultFor(group, catalogue) is { } fallback) result.Add(fallback);
        }

        return result;
    }
}
