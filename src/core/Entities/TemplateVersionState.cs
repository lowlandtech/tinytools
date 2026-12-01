namespace LowlandTech.TinyTools.Core.Entities;

/// <summary>
/// Where a version sits in its life.
///
/// The order is deliberate: a version is created (<see cref="New"/>), edited, saved, and only then can it be
/// validated. Validation is last because it is the only step that proves anything about the content, which is why
/// it is also the step that produces the hash.
/// </summary>
public enum TemplateVersionState
{
    /// <summary>The version exists and has not been edited in this session.</summary>
    New,

    /// <summary>Content differs from what was saved.</summary>
    Editing,

    /// <summary>Saved, or loaded unchanged, and not yet validated.</summary>
    Saved,

    /// <summary>Validated against its own data. A hash exists as the evidence.</summary>
    Valid,
}
