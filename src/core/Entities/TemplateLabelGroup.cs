namespace LowlandTech.TinyTools.Core.Entities;

/// <summary>
/// A group of labels that share a unit, taken from the DSH workitems manager.
///
/// The reference's own definition, read from its source:
/// <code>{ id, name, exclusive, type: 'Points', formula: 'Sum(Labels.Value)' }</code>
///
/// The group is not decoration: it carries the <see cref="Type"/> that says what its labels measure, the
/// <see cref="Exclusive"/> rule that limits an item to one of them, and the <see cref="Formula"/> that turns
/// their values into one number.
/// </summary>
public class TemplateLabelGroup
{
    public Guid Id { get; set; }

    public string Name { get; set; } = "Labels";

    /// <summary>What the group's labels measure, such as Points or Qty.</summary>
    public string Type { get; set; } = "Points";

    /// <summary>
    /// True when a template may carry at most one label from this group.
    ///
    /// Enforced while choosing rather than after the write: picking a second label replaces the first,
    /// because the alternative is a stored state the rule forbids.
    /// </summary>
    public bool Exclusive { get; set; }

    /// <summary>
    /// How the group's value is computed from its labels. <c>Sum(Labels.Value)</c> is the reference's
    /// default, and the reason a label carries a numeric value at all.
    /// </summary>
    public string Formula { get; set; } = "Sum(Labels.Value)";

    public ICollection<TemplateLabel> Labels { get; set; } = [];
}
