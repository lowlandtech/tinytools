using LowlandTech.TinyTools.Core.Entities;

namespace LowlandTech.TinyTools.Frontend.Features.Templates.Workspace;

/// <summary>
/// The state of the workitems-style workspace.
///
/// The shape follows the reference: a command bar (search plus a command menu), a paged list, a
/// draggable split, and a drawer whose sections are versions, labels, group, boards and state.
/// </summary>
public record TemplatesWorkspaceState
{
    // ── data ────────────────────────────────────────────────────────────────
    public IReadOnlyList<Template> Templates { get; init; } = [];
    public IReadOnlyList<TemplateLabel> Labels { get; init; } = [];

    // ── command bar ─────────────────────────────────────────────────────────
    public string Search { get; init; } = string.Empty;
    public string SearchScope { get; init; } = "Search";
    public bool IsCommandMenuOpen { get; init; }

    // ── paging ──────────────────────────────────────────────────────────────
    public int PageIndex { get; init; }
    public int PageSize { get; init; } = 9;

    /// <summary>Items after the search filter, before paging.</summary>
    public IReadOnlyList<Template> Filtered =>
        string.IsNullOrWhiteSpace(Search)
            ? Templates
            : [.. Templates.Where(t => t.Name.Contains(Search, StringComparison.OrdinalIgnoreCase))];

    public int PageCount => Filtered.Count == 0 ? 1 : (Filtered.Count + PageSize - 1) / PageSize;

    /// <summary>The page the reference shows, clamped so a filter cannot leave an empty page.</summary>
    public int CurrentPage => Math.Clamp(PageIndex, 0, PageCount - 1);

    public IReadOnlyList<Template> Page =>
        [.. Filtered.Skip(CurrentPage * PageSize).Take(PageSize)];

    public int TotalItems => Filtered.Count;

    /// <summary>Whether a non-empty search has no matching template to select.</summary>
    public bool HasSearchWithoutResults => !string.IsNullOrWhiteSpace(Search) && Filtered.Count == 0;

    /// <summary>The command shown as active while an unmatched query is ready to become a template.</summary>
    public string ActiveCommand => SelectedTemplateId is not null ? "New version" : HasSearchWithoutResults ? "New template" : SearchScope;

    // ── split and drawer ────────────────────────────────────────────────────
    /// <summary>The list width as a percentage, so the splitter has something to move.</summary>
    public double SplitPercent { get; init; } = 62;
    public Guid? SelectedTemplateId { get; init; }
    public Template? Selected => SelectedTemplateId is { } id ? Templates.FirstOrDefault(t => t.Id == id) : null;

    // ── create ──────────────────────────────────────────────────────────────
    public bool IsCreating { get; init; }
    public bool IsCreatingGroup { get; init; }
    public string NewGroupName { get; init; } = string.Empty;

    public bool IsLoading { get; init; }
    public string? Error { get; init; }

    /// <summary>True once the selected template has been asked for its labels.</summary>
    public bool HasSelection => SelectedTemplateId is not null;
}
