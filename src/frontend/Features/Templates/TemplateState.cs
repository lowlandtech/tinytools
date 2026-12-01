
namespace LowlandTech.TinyTools.Frontend.Features.Templates;

public record TemplateOpenTab(string Key, string Label, string NodeType, Guid EntityId, bool IsPinned = false);

public record TemplateState
{
    // Data
    public IReadOnlyList<Template> AllItems { get; init; } = [];
    public IReadOnlyDictionary<Guid, TemplateVersion?> VersionCache { get; init; }
        = new Dictionary<Guid, TemplateVersion?>();
    public string SearchText { get; init; } = string.Empty;

    // Tree
    public IReadOnlySet<string> ExpandedNodes { get; init; } = new HashSet<string>();
    public string? SelectedNodeKey { get; init; }

    // Create context
    public string? CreateContextType { get; init; }

    /// <summary>
    /// Whether the create form is open.
    ///
    /// This is an explicit flag rather than something a page infers from <see cref="CreateContextType"/>.
    /// The page binds the form's visibility to this property and the markup sets it, so opening the
    /// form is a state transition the renderer observes: the moment it is set, a render cycle makes
    /// the form available to the downstream interactivity that fills it in. Inferring the same
    /// condition from a context value left the form's availability dependent on how that value was
    /// computed, which is what made it invisible to the browser after the click.
    /// </summary>
    public bool IsCreatingTemplate { get; init; }
    public Guid? CreateContextParentId { get; init; }
    public string? CreateContextGroupKey { get; init; }

    // Dynamic tabs
    public IReadOnlyList<TemplateOpenTab> OpenTabs { get; init; } = [];
    public string? ActiveTabKey { get; init; } = "session";

    // Editor buffers (for active version tab)
    public string VersionContent { get; init; } = string.Empty;
    public string VersionText { get; init; } = string.Empty;
    public string VersionJson { get; init; } = string.Empty;

    // Version navigation per template
    public Guid? ActiveVersionTemplateId { get; init; }
    public IReadOnlyList<TemplateVersion> Versions { get; init; } = [];
    public int VersionIndex { get; init; }

    // Sub-tab within version/template tab
    public string VersionSubTab { get; init; } = "content";

    // Validation
    public TemplateValidation? ValidationResult { get; init; }
    public bool IsValidating { get; init; }
    public bool IsValidatingAll { get; init; }
    public string? ValidationError { get; init; }

    /// <summary>
    /// The fingerprint of the exact editor content the server last accepted as valid.
    ///
    /// "Valid" is a property of the bytes being saved, not of the last version that happened
    /// to be checked. Comparing this with <see cref="ContentFingerprint"/> is what makes a
    /// stale verdict impossible: any edit changes the fingerprint, which invalidates the
    /// answer without needing to reason about ordering.
    /// </summary>
    public string? ValidatedFingerprint { get; init; }

    /// <summary>A stable signature of the content, data and text currently in the editor.</summary>
    public string ContentFingerprint => Fingerprint(VersionContent, VersionJson, VersionText);

    /// <summary>True only when the server has accepted exactly what is in the editor now.</summary>
    public bool IsCurrentContentValid =>
        ValidatedFingerprint is not null
        && string.Equals(ValidatedFingerprint, ContentFingerprint, StringComparison.Ordinal);

    /// <summary>
    /// Save is available whenever there is something to write.
    ///
    /// It used to require <see cref="IsCurrentContentValid"/>, which made edited content unsaveable: the Editing
    /// state offers Save and not Validate, so a version could be neither saved nor validated and the only way out
    /// was Cancel. Validation stays a deliberate act - it is what produces the hash - not a precondition for
    /// persisting work in progress.
    /// </summary>
    public bool CanSave => !IsValidating && !IsSaving && (IsDirty || IsEditing);

    private static string Fingerprint(string content, string json, string text) =>
        string.Create(
            content.Length + json.Length + text.Length + 2,
            (content, json, text),
            static (span, value) =>
            {
                value.content.AsSpan().CopyTo(span);
                span[value.content.Length] = '\u001f';
                value.json.AsSpan().CopyTo(span[(value.content.Length + 1)..]);
                span[value.content.Length + 1 + value.json.Length] = '\u001f';
                value.text.AsSpan().CopyTo(span[(value.content.Length + value.json.Length + 2)..]);
            });

    // Rendering
    public string? RenderedOutput { get; init; }
    public bool IsRendering { get; init; }
    public string? RenderError { get; init; }

    // Dirty tracking
    /// <summary>
    /// The version's lifecycle state, derived from the evidence the store holds.
    ///
    /// It is computed rather than stored: a hash means validated, a dirty flag means editing, and anything else is
    /// saved. Storing it separately would let a version claim a state its content has not earned.
    /// </summary>
    public TemplateVersionState VersionState =>
        // Validation first: it is the only state that carries a hash, so it is the strongest evidence.
        IsCurrentContentValid || CurrentVersion is { Hash.Length: > 0 }
            ? TemplateVersionState.Valid
            : IsEditing || IsDirty
                ? TemplateVersionState.Editing
                : IsSaving
                    ? TemplateVersionState.Saved
                    // A version that has been neither edited nor saved in this session is New, which is what
                    // offers Edit. Without this the New state was unreachable.
                    : TemplateVersionState.New;

    /// <summary>True once the current version has been saved in this session.</summary>
    public bool IsSaving { get; init; }

    /// <summary>
    /// True while the user is editing the current version.
    ///
    /// Separate from <see cref="IsDirty"/> on purpose: entering edit mode changes nothing, so it must not
    /// claim the content differs from what was saved - which would make the unsaved-changes guard refuse every
    /// template switch for a version the user has not touched.
    /// </summary>
    public bool IsEditing { get; init; }

    public bool IsDirty { get; init; }
    public bool SuppressDirty { get; init; }
    public bool ShowDirtyDialog { get; init; }
    public string? PendingNodeKey { get; init; }
    public string? PendingLabel { get; init; }
    public string? PendingNodeType { get; init; }
    public Guid? PendingEntityId { get; init; }

    // Computed
    public TemplateVersion? CurrentVersion =>
        Versions.Count > 0 && VersionIndex >= 0 && VersionIndex < Versions.Count
            ? Versions[VersionIndex]
            : null;

    // Helpers
    public Template? FindTemplate(Guid id) =>
        AllItems.FirstOrDefault(t => t.Id == id);

    public TemplateVersion? FindVersion(Guid id) =>
        AllItems.SelectMany(t => t.Versions).FirstOrDefault(v => v.Id == id);

    public TemplatePackage? FindPackage(Guid id) =>
        AllItems.SelectMany(t => t.Packages).FirstOrDefault(p => p.Id == id);
}
