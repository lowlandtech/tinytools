using System.ComponentModel.DataAnnotations;

namespace LowlandTech.TinyTools.Frontend.Features.Templates;

/// <summary>
/// The edit model for creating a template.
///
/// A template is more than a name: it is content, the data that content renders against, and the
/// expected text. Collecting only the name produced half-formed templates that looked complete in
/// the list and had nothing in them, so the form collects all four and the validator marks the parts
/// that cannot be empty.
///
/// A model rather than loose fields because Blazor's <c>EditForm</c> requires one: it owns the
/// form's event handling and re-renders after a handler runs.
/// </summary>
public sealed class CreateTemplateModel
{
    [Required(ErrorMessage = "A template name is required.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "The name must be between 1 and 200 characters.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>The template body. Required: a template with no body renders nothing.</summary>
    [Required(ErrorMessage = "Template content is required.")]
    [StringLength(200_000, ErrorMessage = "The content is larger than the API accepts.")]
    public string Content { get; set; } = string.Empty;

    /// <summary>The data the content renders against. Optional, but must be valid JSON when given.</summary>
    public string Json { get; set; } = "{}";

    /// <summary>The expected output. Optional: it is what validation compares against.</summary>
    public string Text { get; set; } = string.Empty;
}
