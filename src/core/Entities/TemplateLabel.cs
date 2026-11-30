namespace LowlandTech.TinyTools.Core.Entities;

/// <summary>
/// A label attached to a template.
///
/// Labels are the workitems manager's own concept: a catalogue entry with a title, a colour and an
/// optional group, several of which can be attached to one item. Templates had no equivalent, so
/// this is new rather than moved - the workspace layout is the reason it exists.
/// </summary>
public class TemplateLabel
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>A hex colour, used for the chip's dot.</summary>
    public string Color { get; set; } = "#6d5cff";

    /// <summary>The catalogue group this label belongs to, or null when ungrouped.</summary>
    public string? Group { get; set; }

    /// <summary>The templates carrying this label.</summary>
    public ICollection<Template> Templates { get; set; } = [];
}
