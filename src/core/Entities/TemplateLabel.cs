namespace LowlandTech.TinyTools.Core.Entities;

/// <summary>
/// A label attached to a template, belonging to a group.
///
/// The reference's own definition, read from its source:
/// <code>{ id, title, color, value, groupId }</code>
///
/// <see cref="Value"/> was called <c>weight</c> in an earlier version of the reference and the rename is
/// meaningful: the number both orders labels within their group and is what the group's formula sums. It is
/// therefore a value, not a sort hint.
/// </summary>
public class TemplateLabel
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>A hex colour, used for the chip's dot and the editor's swatch.</summary>
    public string Color { get; set; } = "#6d5cff";

    /// <summary>The number this label contributes to its group's formula, and its sort order.</summary>
    public double Value { get; set; } = 1;

    /// <summary>The group this label belongs to, or null when it belongs to none.</summary>
    public Guid? GroupId { get; set; }

    public TemplateLabelGroup? Group { get; set; }

    /// <summary>
    /// True when this label applies if nothing else from its group does.
    ///
    /// A default is per label rather than per group because a group may hold several, and only one of them
    /// stands in when the item carries none.
    /// </summary>
    public bool IsDefault { get; set; }

    /// <summary>The templates carrying this label.</summary>
    public ICollection<Template> Templates { get; set; } = [];
}
