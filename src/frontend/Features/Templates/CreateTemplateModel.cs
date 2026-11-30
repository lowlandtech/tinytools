using System.ComponentModel.DataAnnotations;

namespace LowlandTech.TinyTools.Frontend.Features.Templates;

/// <summary>
/// The edit model for creating a template.
///
/// A model rather than a loose field because Blazor's <c>EditForm</c> requires one: it owns the
/// form's event handling and validation, and re-renders after a handler runs. A naked form with a
/// bound field depended on the browser's submit path, which is why the state changed while the
/// component never re-rendered.
/// </summary>
public sealed class CreateTemplateModel
{
    [Required(ErrorMessage = "A template name is required.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "The name must be between 1 and 200 characters.")]
    public string Name { get; set; } = string.Empty;
}
