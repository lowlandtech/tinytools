using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LowlandTech.TinyTools.Frontend.Features.Templates.Workspace;

/// <summary>
/// A node in the template tree, bound to a class so that a change to the bound instance
/// re-renders that slot.
///
/// This type deliberately lives *outside* the redux store. The store owns shared state
/// (<see cref="TemplateState"/>), which is replaced wholesale by the reducer and therefore
/// notifies through <c>ITemplateStore.Changed</c>. A node is a view slot: the store says which
/// node is selected and expanded, and the slot class carries what the tree renders. Because it
/// is not redux state it implements <see cref="INotifyPropertyChanged"/>, which the owning
/// component subscribes to during initialization and detaches in <c>Dispose</c>.
/// </summary>
public sealed class TemplateTreeSlot : INotifyPropertyChanged, IDisposable
{
    private string label;
    private bool isSelected;
    private bool isExpanded;
    private int versionCount;
    private bool? isValid;

    public TemplateTreeSlot(string key, string label, string nodeType, Guid entityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        this.label = label;
        Key = key;
        NodeType = nodeType;
        EntityId = entityId;
    }

    public string Key { get; }

    public string NodeType { get; }

    public Guid EntityId { get; }

    public string Label
    {
        get => label;
        set => Set(ref label, value);
    }

    public bool IsSelected
    {
        get => isSelected;
        set => Set(ref isSelected, value);
    }

    public bool IsExpanded
    {
        get => isExpanded;
        set => Set(ref isExpanded, value);
    }

    public int VersionCount
    {
        get => versionCount;
        set => Set(ref versionCount, value);
    }

    /// <summary>The persisted validation verdict, or null when it has never been validated.</summary>
    public bool? IsValid
    {
        get => isValid;
        set => Set(ref isValid, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc />
    public void Dispose() => PropertyChanged = null;

    private void Set<T>(ref T field, T value, [CallerMemberName] string? property = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
    }
}
