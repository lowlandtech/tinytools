#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US20.WorkflowAuthoring.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US20.WorkflowAuthoring;

/// <summary>
/// A workflow is authored from the page, end to end.
///
/// The reducer facts prove the rules; this proves the surface. It observes a real workflow in a real browser: the
/// card is reachable, its ordered steps render, reordering and removing work, and saving appends an immutable
/// version rather than changing the one that was there.
/// </summary>
[Trait(Spec.SPEC, "3362")]
[Trait(Spec.SC, "02")]
[UserStory("02", "A workflow is authored, reordered and saved from the existing workspace")]
public sealed class SC02_WorkflowJourney : IClassFixture<WorkflowJourneyUseCase>
{
    private readonly WorkflowJourneyUseCase useCase;

    public SC02_WorkflowJourney(WorkflowJourneyUseCase useCase) => this.useCase = useCase;

    [Given("a workflow with a template step and a command step")]
    [When("it is opened, reordered, trimmed and saved")]
    [Then("each observation should be recorded")]
    private void Given() => useCase.Results["Given"] = true;

    [Then("the seeded flag should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheWorkflowWasCreatedOverTheApi() => useCase.Results["Seeded"].Should().Be(true);

    [Then("the card visible flag should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheWorkflowIsReachableFromTheList() => useCase.Results["CardVisible"].Should().Be(true);


    [Then("the steps rendered should be 2")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_ItsStepsRenderInTheEditorSlot() => useCase.Results["StepsRendered"].Should().Be(2);

    [Then("the has template step flag should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_ATemplateStepIsShown() => useCase.Results["HasTemplateStep"].Should().Be(true);

    [Then("the has command step flag should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_ACommandStepIsShown() => useCase.Results["HasCommandStep"].Should().Be(true);

    [Then("the command now first flag should be true")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_AStepCanBeReordered() => useCase.Results["CommandNowFirst"].Should().Be(true);

    [Then("the after remove count should be 1")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_AStepCanBeRemoved() => useCase.Results["AfterRemoveCount"].Should().Be(1);

    [Then("the version count after save should be 2")]
    [Trait("UAC", "08"), Fact]
    public void UAC08_SavingAppendsAVersion() => useCase.Results["VersionCountAfterSave"].Should().Be(2);

    [Then("the name field present should be true")]
    [Trait("UAC", "10"), Fact]
    public void UAC10_TheNameIsEditable() => useCase.Results["NameFieldPresent"].Should().Be(true);

    [Then("the saved name should be exact")]
    [Trait("UAC", "11"), Fact]
    public void UAC11_A_RenameIsSaved() => useCase.Results["SavedName"].Should().Be("RenamedDelivery");

    [Then("the default is opened version should be true")]
    [Trait("UAC", "12"), Fact]
    public void UAC12_TheDefaultIsTheOpenedVersion() => useCase.Results["DefaultIsOpenedVersion"].Should().Be(true);

    [Then("the default cleared should be true")]
    [Trait("UAC", "13"), Fact]
    public void UAC13_TheDefaultCanBeCleared() => useCase.Results["DefaultCleared"].Should().Be(true);

    [Then("the first version step count should be 2")]
    [Trait("UAC", "09"), Fact]
    public void UAC09_TheEarlierVersionIsUnchanged() => useCase.Results["FirstVersionStepCount"].Should().Be(2);
}
#endif