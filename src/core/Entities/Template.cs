namespace LowlandTech.TinyTools.Core.Entities;

public class Template
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<TemplateVersion> Versions { get; set; } = [];
    public ICollection<TemplatePackage> Packages { get; set; } = [];

    /// <summary>Labels attached to this template, shown as chips in the workspace.</summary>
    public ICollection<TemplateLabel> Labels { get; set; } = [];
}
