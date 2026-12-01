#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Core.Entities;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle;

/// <summary>
/// Where a version can be and how it gets there. The transitions are captured once and each fact asserts one of
/// them, so a broken rule is pinpointed rather than reported as "the lifecycle is wrong".
/// </summary>
[Trait(Spec.SPEC, "3360")]
[Trait(Spec.SC, "01")]
[UserStory("01", "A version moves New, Editing, Saved, Valid")]
public sealed class SC01_VersionLifecycle : IClassFixture<VersionLifecycleUseCase>
{
    private readonly VersionLifecycleUseCase useCase;

    public SC01_VersionLifecycle(VersionLifecycleUseCase useCase)
    {
        this.useCase = useCase;

        // The capture must run before the facts read it, and xUnit does not invoke a private Given method.
        useCase.Capture();
    }

    [Given("versions with and without a hash")]
    [When("every transition and action set is read")]
    [Then("each result should be captured")]
    private void Given() => useCase.Capture();

    [Then("the load without hash should be saved")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_LoadingWithoutAHashIsSaved() => useCase.Cases["LoadWithoutHash"].Should().Be(TemplateVersionState.Saved);

    [Then("the load with hash should be valid")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_LoadingWithAHashIsValid() => useCase.Cases["LoadWithHash"].Should().Be(TemplateVersionState.Valid);

    [Then("the changed should be editing")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_ChangingContentEntersEditing() => useCase.Cases["Changed"].Should().Be(TemplateVersionState.Editing);

    [Then("the saved should be saved")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_SavingLeavesTheVersionSaved() => useCase.Cases["Saved"].Should().Be(TemplateVersionState.Saved);

    [Then("the validated should be valid")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_SuccessfulValidationIsValid() => useCase.Cases["Validated"].Should().Be(TemplateVersionState.Valid);

    [Then("the failed should be saved")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_FailedValidationCannotClaimValidity() => useCase.Cases["Failed"].Should().Be(TemplateVersionState.Saved);

    [Then("the cancelled should be saved")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_CancellingReturnsToSaved() => useCase.Cases["Cancelled"].Should().Be(TemplateVersionState.Saved);

    [Then("the new actions should be exact")]
    [Trait("UAC", "08"), Fact]
    public void UAC08_NewOffersOnlyEdit() => useCase.Cases["NewActions"].Should().Be(new VersionActions(true, false, false, false));

    [Then("the editing actions should be exact")]
    [Trait("UAC", "09"), Fact]
    public void UAC09_EditingOffersCancelAndSave() => useCase.Cases["EditingActions"].Should().Be(new VersionActions(false, true, true, false));

    [Then("the saved actions should be exact")]
    [Trait("UAC", "10"), Fact]
    public void UAC10_SavedOffersCancelAndValidate() => useCase.Cases["SavedActions"].Should().Be(new VersionActions(false, true, false, true));

    [Then("the valid actions should be exact")]
    [Trait("UAC", "11"), Fact]
    public void UAC11_ValidOffersValidateAgain() => useCase.Cases["ValidActions"].Should().Be(new VersionActions(false, false, false, true));
}
#endif
