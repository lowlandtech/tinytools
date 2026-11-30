namespace LowlandTech.TinyTools.Core.Abstractions;

using LowlandTech.TinyTools.Core.Entities;

/// <summary>
/// The template library the server exposes: the aggregate, its versions and the
/// validation of one version against its own recorded test data.
/// </summary>
public interface ITemplateLibrary
{
    Task<List<Template>> ListAsync(CancellationToken ct = default);

    Task<Template?> GetAsync(Guid id, CancellationToken ct = default);

    Task<Template> CreateAsync(Template template, CancellationToken ct = default);

    Task<Template?> UpdateAsync(Template template, CancellationToken ct = default);

    /// <summary>Creates a numbered version under a template without changing its current default.</summary>
    Task<TemplateVersion?> CreateVersionAsync(Guid templateId, TemplateVersionDraft draft, CancellationToken ct = default);

    /// <summary>Sets or clears a template's default version, enforcing at most one default at a time.</summary>
    Task<bool> SetVersionDefaultAsync(Guid templateId, Guid versionId, TemplateVersionDefaultChange change, CancellationToken ct = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Renders the version's content with its test JSON and compares the result
    /// with its expected text. Returns null when the version does not exist and
    /// fails with a named error when the version carries no test data.
    /// </summary>
    Task<TemplateValidation> ValidateVersionAsync(Guid versionId, CancellationToken ct = default);

    /// <summary>
    /// Renders a template body against its data and returns the produced text.
    ///
    /// Separate from <see cref="ValidateVersionAsync"/> on purpose: validation compares against a
    /// stored expectation, while rendering shows what the engine produces for arbitrary content
    /// the user is still editing. A refusal throws with the engine's own message.
    /// </summary>
    Task<string> RenderAsync(string template, string json, CancellationToken ct = default);
}

/// <summary>The editable fields copied into a newly created template version.</summary>
public sealed record TemplateVersionDraft(string Content, string? Json, string? Text, string DataType = "Workspace");

/// <summary>Whether the selected version should be the template's default.</summary>
public sealed record TemplateVersionDefaultChange(bool IsDefault);

/// <summary>The outcome of rendering a version and comparing it with its expected text.</summary>
/// <param name="Valid">Whether the rendered output matches the expected text.</param>
/// <param name="Output">The normalized rendered output.</param>
/// <param name="Expected">The normalized expected text.</param>
public sealed record TemplateValidation(bool Valid, string Output, string Expected);
