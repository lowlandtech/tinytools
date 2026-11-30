using LowlandTech.TinyTools.Core.Entities;

namespace LowlandTech.TinyTools.Frontend.Features.Templates.Workspace;

/// <summary>
/// The workspace reducer: a pure function of state and action.
///
/// Nothing here touches the network or a clock, so a test can dispatch and read the result with no
/// wait. That is what lets the component tests stay free of timers.
/// </summary>
public static class TemplatesWorkspaceReducer
{
    public static TemplatesWorkspaceState Reduce(TemplatesWorkspaceState state, object action) => action switch
    {
        WorkspaceLoaded a => state with
        {
            Templates = a.Templates,
            Labels = a.Labels,
            IsLoading = false,
            Error = null,
        },

        WorkspaceFailed a => state with { IsLoading = false, Error = a.Error },

        WorkspaceSearchChanged a => state with
        {
            Search = a.Search,
            // A new filter starts at the first page: staying on page 4 of a one-page result shows
            // an empty list and looks like a bug.
            PageIndex = 0,
        },

        WorkspaceSearchScopeChanged a => state with { SearchScope = a.Scope },

        WorkspaceCommandMenuToggled a => state with { IsCommandMenuOpen = a.IsOpen },

        WorkspacePageChanged a => state with { PageIndex = Math.Clamp(a.PageIndex, 0, Math.Max(0, state.PageCount - 1)) },

        WorkspaceSplitChanged a => state with { SplitPercent = Math.Clamp(a.Percent, 25, 80) },

        WorkspaceTemplateSelected a => state with { SelectedTemplateId = a.TemplateId },

        WorkspaceCreateOpened a => state with { IsCreating = a.IsOpen, IsCommandMenuOpen = false },

        WorkspaceCreateGroupOpened a => state with { IsCreatingGroup = a.IsOpen, IsCommandMenuOpen = false },

        WorkspaceGroupNameChanged a => state with { NewGroupName = a.Name },

        WorkspaceLabelAdded a => state with
        {
            Labels = [.. state.Labels, a.Label],
            // Attaching a label to the selected template is a template change, so the template list
            // reflects it without the drawer having to hold its own copy.
            Templates = Attach(state.Templates, state.SelectedTemplateId, a.Label),
        },

        WorkspaceLabelRemoved a => state with
        {
            Labels = [.. state.Labels.Where(label => label.Id != a.LabelId)],
            Templates = Detach(state.Templates, state.SelectedTemplateId, a.LabelId),
        },

        WorkspaceTemplateLabelsChanged a => state with
        {
            Templates = ReplaceLabels(state.Templates, state.SelectedTemplateId, a.Labels),
        },

        _ => state,
    };

    private static IReadOnlyList<Template> Attach(
        IReadOnlyList<Template> templates, Guid? templateId, TemplateLabel label)
    {
        if (templateId is not { } id) return templates;

        return
        [
            .. templates.Select(template => template.Id != id ? template : new Template
            {
                Id = template.Id,
                Name = template.Name,
                IsActive = template.IsActive,
                Versions = template.Versions,
                Packages = template.Packages,
                Labels = [.. template.Labels, label],
            }),
        ];
    }

    private static IReadOnlyList<Template> Detach(
        IReadOnlyList<Template> templates, Guid? templateId, Guid labelId)
    {
        if (templateId is not { } id) return templates;

        return
        [
            .. templates.Select(template => template.Id != id ? template : new Template
            {
                Id = template.Id,
                Name = template.Name,
                IsActive = template.IsActive,
                Versions = template.Versions,
                Packages = template.Packages,
                Labels = [.. template.Labels.Where(label => label.Id != labelId)],
            }),
        ];
    }

    private static IReadOnlyList<Template> ReplaceLabels(
        IReadOnlyList<Template> templates, Guid? templateId, IReadOnlyList<TemplateLabel> labels)
    {
        if (templateId is not { } id) return templates;

        return
        [
            .. templates.Select(template => template.Id != id ? template : new Template
            {
                Id = template.Id,
                Name = template.Name,
                IsActive = template.IsActive,
                Versions = template.Versions,
                Packages = template.Packages,
                Labels = [.. labels],
            }),
        ];
    }
}