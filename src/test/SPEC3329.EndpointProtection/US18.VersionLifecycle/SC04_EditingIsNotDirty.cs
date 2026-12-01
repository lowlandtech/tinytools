#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Frontend.Features.Templates;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle;

/// <summary>
/// The reported trap, at the level where it actually happened.
///
/// Pressing Edit dispatched TemplateMarkDirty, whose meaning is "the content differs from what was saved". Nothing
/// had been typed, so IsDirty became true and every guard asking "are there unsaved changes?" answered yes - which
/// is why the user saw the save-first error and could not leave the template.
///
/// Asserted against the reducer, so it runs in milliseconds and fails the moment the distinction between entering
/// edit mode and changing content is lost.
/// </summary>
[Trait(Spec.SPEC, "3360")]
[Trait(Spec.SC, "04")]
[UserStory("04", "Entering edit mode does not claim the content changed")]
public sealed class SC04_EditingIsNotDirty : IClassFixture<EditingDirtyUseCase>
{
    private readonly EditingDirtyUseCase useCase;

    public SC04_EditingIsNotDirty(EditingDirtyUseCase useCase)
    {
        this.useCase = useCase;

        // xUnit does not invoke a private Given, so the capture runs here before any fact reads it.
        useCase.Capture();
    }

    [Given("a version loaded from the server")]
    [When("the user enters edit mode, types, and cancels")]
    [Then("each resulting state should be captured")]
    private void Given() { }

    [Then("the entering edit should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_EnteringEditModeSetsTheMode() => useCase.Cases["Editing"].IsEditing.Should().Be(true);

    [Then("the entering dirty should be false")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_EnteringEditModeDoesNotMarkContentDirty() => useCase.Cases["Editing"].IsDirty.Should().Be(false);

    [Then("the editing state should be editing")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_EditModeDerivesTheEditingState() => useCase.Cases["Editing"].VersionState.Should().Be(TemplateVersionState.Editing);

    [Then("the typed dirty should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_TypingStillMarksContentDirty() => useCase.Cases["Typed"].IsDirty.Should().Be(true);

    [Then("the cancelled dirty should be false")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_CancelClearsTheDirtyFlag() => useCase.Cases["Cancelled"].IsDirty.Should().Be(false);

    [Then("the cancelled editing should be false")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_CancelClearsTheMode() => useCase.Cases["Cancelled"].IsEditing.Should().Be(false);

    [Then("the old action dirty should be true")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_TheOldActionIsWhatCausedTheTrap() => useCase.Cases["OldAction"].IsDirty.Should().Be(true);

    [Then("the old action editing should be false")]
    [Trait("UAC", "08"), Fact]
    public void UAC08_TheOldActionNeverEnteredEditMode() => useCase.Cases["OldAction"].IsEditing.Should().Be(false);
}
#endif
