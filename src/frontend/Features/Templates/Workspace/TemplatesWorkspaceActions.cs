using LowlandTech.TinyTools.Core.Entities;

namespace LowlandTech.TinyTools.Frontend.Features.Templates.Workspace;

// ── data ──
public record WorkspaceLoaded(IReadOnlyList<Template> Templates, IReadOnlyList<TemplateLabel> Labels);
public record WorkspaceFailed(string Error);

// ── command bar ──
public record WorkspaceSearchChanged(string Search);
public record WorkspaceSearchScopeChanged(string Scope);
public record WorkspaceCommandMenuToggled(bool IsOpen);

// ── paging ──
public record WorkspacePageChanged(int PageIndex);

// ── split and selection ──
public record WorkspaceSplitChanged(double Percent);
public record WorkspaceTemplateSelected(Guid? TemplateId);

// ── create ──
public record WorkspaceCreateOpened(bool IsOpen);
public record WorkspaceCreateGroupOpened(bool IsOpen);
public record WorkspaceGroupNameChanged(string Name);

// ── labels ──
public record WorkspaceLabelAdded(TemplateLabel Label);
public record WorkspaceLabelRemoved(Guid LabelId);
public record WorkspaceTemplateLabelsChanged(IReadOnlyList<TemplateLabel> Labels);
