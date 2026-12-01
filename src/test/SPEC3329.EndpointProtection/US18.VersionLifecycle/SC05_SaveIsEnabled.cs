#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle;

/// <summary>
/// Editing must enable Save.
///
/// The reported defect: the head offered Save while Editing, but Save was disabled until the content had been
/// validated - and Editing offers no Validate. A version could be neither saved nor validated, so the only way out
/// was Cancel. These facts pin each step that decides it.
/// </summary>
[Trait(Spec.SPEC, "3360")]
[Trait(Spec.SC, "05")]
[UserStory("05", "Editing enables Save so work in progress can be persisted")]
public sealed class SC05_SaveIsEnabled : IClassFixture<SaveEnabledUseCase>
{
    private readonly SaveEnabledUseCase useCase;

    public SC05_SaveIsEnabled(SaveEnabledUseCase useCase)
    {
        this.useCase = useCase;

        // xUnit does not invoke a private Given, so the capture runs before any fact reads it.
        useCase.Capture();
    }

    [Given("a version that is loaded, edited, and edited after validation")]
    [When("the save availability of each state is read")]
    [Then("each result should be captured")]
    private void Given() { }

    [Then("the load can save should be false")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_AnUnchangedVersionHasNothingToSave() => useCase.Cases["Load"].CanSave.Should().Be(false);

    [Then("the editing can save should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_EnteringEditModeEnablesSave() => useCase.Cases["Editing"].CanSave.Should().Be(true);

    [Then("the typed can save should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TypingKeepsSaveEnabled() => useCase.Cases["Typed"].CanSave.Should().Be(true);

    [Then("the edited after validation can save should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_EditingValidatedContentStillAllowsSave() => useCase.Cases["EditedAfterValidation"].CanSave.Should().Be(true);

    [Then("the saving can save should be false")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_SavingDisablesASecondPress() => useCase.Cases["Saving"].CanSave.Should().Be(false);
}
#endif