using LowlandTech.TinyTools.Core.Entities;

namespace LowlandTech.TinyTools.Api.Contracts;

/// <summary>
/// The wire shape of a template. The entities carry navigations in both
/// directions, so returning them directly would serialize a cycle; the response
/// names the fields the contract owns and drops the back-references.
/// </summary>
public sealed record TemplateResponse(
    Guid Id,
    string Name,
    bool IsActive,
    IReadOnlyList<TemplateVersionResponse> Versions,
    IReadOnlyList<TemplatePackageResponse> Packages,
    IReadOnlyList<TemplateLabelResponse> Labels);

    /// <summary>A label as a client sees it: the chip, its value, and the group it belongs to.</summary>
public sealed record TemplateLabelResponse(
    Guid Id,
    string Title,
    string Color,
    double Value,
    Guid? GroupId,
    TemplateLabelGroupResponse? Group,
    bool IsDefault);

/// <summary>A label group as a client sees it: its type, exclusivity and formula.</summary>
public sealed record TemplateLabelGroupResponse(
    Guid Id,
    string Name,
    string Type,
    bool Exclusive,
    string Formula);

public sealed record TemplateVersionResponse(
    Guid Id,
    string Name,
    bool IsActive,
    string Content,
    string Hash,
    string DataType,
    string? Json,
    string? Text,
    bool? IsValid,
    Guid TemplateId);

public sealed record TemplatePackageResponse(
    Guid Id,
    string Name,
    bool IsActive,
    string PackageVersion,
    IReadOnlyList<TemplateImportResponse> Imports);

public sealed record TemplateImportResponse(Guid Id, string Name, bool IsActive, Guid PackageId);

public static class TemplateContracts
{
    public static TemplateResponse ToResponse(this Template template) => new(
        template.Id,
        template.Name,
        template.IsActive,
        template.Versions
            .OrderBy(version => version.Name, StringComparer.Ordinal)
            .Select(version => version.ToResponse())
            .ToList(),
        template.Packages.Select(package => package.ToResponse()).ToList(),
        // Labels travel with the template: the workspace renders them as chips and the picker
        // needs their group to apply exclusivity.
        template.Labels.Select(label => label.ToResponse()).ToList());


/// <summary>A label group as a client sees it: its type, exclusivity and formula.</summary>
public static TemplateLabelResponse ToResponse(this TemplateLabel label) => new(
    label.Id,
    label.Title,
    label.Color,
    label.Value,
    label.GroupId,
    label.Group?.ToResponse(),
    label.IsDefault);

public static TemplateLabelGroupResponse ToResponse(this TemplateLabelGroup group) => new(
    group.Id,
    group.Name,
    group.Type,
    group.Exclusive,
    group.Formula);

public static TemplateVersionResponse ToResponse(this TemplateVersion version) => new(
        version.Id,
        version.Name,
        version.IsActive,
        version.Content,
        version.Hash,
        version.DataType,
        version.Json,
        version.Text,
        version.IsValid,
        version.TemplateId);

    public static TemplatePackageResponse ToResponse(this TemplatePackage package) => new(
        package.Id,
        package.Name,
        package.IsActive,
        package.PackageVersion,
        package.Imports.Select(import => import.ToResponse()).ToList());

    public static TemplateImportResponse ToResponse(this TemplateImport import) => new(
        import.Id,
        import.Name,
        import.IsActive,
        import.PackageId);
}