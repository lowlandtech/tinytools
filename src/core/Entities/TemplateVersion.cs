namespace LowlandTech.TinyTools.Core.Entities;

public class TemplateVersion
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public string Content { get; set; } = string.Empty;
    public string Hash { get; set; } = string.Empty;
    public string DataType { get; set; } = "Workspace";
    public string? Json { get; set; }
    public string? Text { get; set; }
    public bool? IsValid { get; set; }

    /// <summary>
    /// Where this version sits in its life. Derived through
    /// <see cref="TemplateVersionLifecycle"/> rather than assigned, so it cannot claim a state its content has not
    /// earned.
    /// </summary>
    public TemplateVersionState State { get; set; } = TemplateVersionState.Saved;
    public Guid TemplateId { get; set; }

    public Template Template { get; set; } = null!;
}
