namespace LowlandTech.TinyTools.Core.Entities;

/// <summary>
/// The version lifecycle, as a function rather than a convention.
///
/// Keeping the transitions here means no screen can invent a state: the only way to reach
/// <see cref="TemplateVersionState.Valid"/> is with a hash, the only way to reach
/// <see cref="TemplateVersionState.Editing"/> is changed content, and the head's buttons are a direct read of the
/// result.
/// </summary>
public static class TemplateVersionLifecycle
{
    /// <summary>
    /// The state a stored version is in when it is loaded: valid if it carries a hash, otherwise saved.
    ///
    /// A hash is the record that validation succeeded, so its presence is what distinguishes the two - there is no
    /// separate flag that could disagree with it.
    /// </summary>
    public static TemplateVersionState OnLoad(TemplateVersion version)
    {
        ArgumentNullException.ThrowIfNull(version);

        return string.IsNullOrWhiteSpace(version.Hash)
            ? TemplateVersionState.Saved
            : TemplateVersionState.Valid;
    }

    /// <summary>Content changed, so the version is being edited.</summary>
    public static TemplateVersionState OnContentChanged() => TemplateVersionState.Editing;

    /// <summary>Saving leaves the version saved, and drops any hash the previous content earned.</summary>
    public static TemplateVersionState OnSaved() => TemplateVersionState.Saved;

    /// <summary>
    /// A validation result moves the version to valid only when it succeeded, and to saved when it did not.
    ///
    /// A failed validation cannot leave a version that claims to be valid.
    /// </summary>
    public static TemplateVersionState OnValidated(bool isValid) =>
        isValid ? TemplateVersionState.Valid : TemplateVersionState.Saved;

    /// <summary>Editing abandoned: the stored content is back, so the version is what it was saved as.</summary>
    public static TemplateVersionState OnCancelled() => TemplateVersionState.Saved;

    /// <summary>
    /// The buttons the head offers in a state.
    ///
    /// New shows Edit because there is nothing to save yet; Editing shows Cancel and Save; Saved shows Cancel and
    /// Validate, because validating is the next thing that can be done. Valid keeps Validate: re-validating is how
    /// a user confirms content that has not changed.
    /// </summary>
    public static VersionActions ActionsFor(TemplateVersionState state) => state switch
    {
        TemplateVersionState.New => new VersionActions(Edit: true, Cancel: false, Save: false, Validate: false),
        TemplateVersionState.Editing => new VersionActions(Edit: false, Cancel: true, Save: true, Validate: false),
        TemplateVersionState.Saved => new VersionActions(Edit: false, Cancel: true, Save: false, Validate: true),
        TemplateVersionState.Valid => new VersionActions(Edit: false, Cancel: false, Save: false, Validate: true),
        _ => new VersionActions(false, false, false, false),
    };
}

/// <summary>Which actions a state offers. Named so a view binds to it instead of re-deriving the rules.</summary>
public sealed record VersionActions(bool Edit, bool Cancel, bool Save, bool Validate);
