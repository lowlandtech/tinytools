#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US20.WorkflowAuthoring.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US20.WorkflowAuthoring;

/// <summary>
/// Authoring a workflow is editing an ordered step list.
///
/// Ordering, refusal and dirty tracking are reducer transitions, so they are proven here rather than through a
/// browser: a rule that is pure should be tested purely, and it runs in milliseconds.
/// </summary>
[Trait(Spec.SPEC, "3362")]
[Trait(Spec.SC, "01")]
[UserStory("01", "A workflow is authored as an ordered list of template and command steps")]
public sealed class SC01_WorkflowAuthoring : IClassFixture<WorkflowAuthoringUseCase>
{
    private readonly WorkflowAuthoringUseCase useCase;

    public SC01_WorkflowAuthoring(WorkflowAuthoringUseCase useCase)
    {
        this.useCase = useCase;

        // xUnit does not invoke a private Given, so the capture runs before any fact reads it.
        useCase.Capture();
    }

    [Given("a workflow document opened for editing")]
    [When("steps are added, reordered, edited and removed")]
    [Then("each resulting state should be captured")]
    private void Given() { }

    [Then("the with template steps should be 1")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_AStepCanBeAdded() => useCase.Case("WithTemplate").StepCount.Should().Be(1);

    [Then("the with both steps should be 2")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_MixedStepsCoexist() => useCase.Case("WithBoth").StepCount.Should().Be(2);

    [Then("the second type should be command")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TheOrderIsTheListOrder() => useCase.Case("WithBoth").SecondType.Should().Be("command");

    [Then("the reordered first type should be command")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_AStepCanBeMovedToTheFront() => useCase.Case("Reordered").FirstType.Should().Be("command");

    [Then("the reordered count should be 2")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_ReorderingKeepsEveryStep() => useCase.Case("Reordered").StepCount.Should().Be(2);

    [Then("the removed count should be 1")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_AStepCanBeRemoved() => useCase.Case("Removed").StepCount.Should().Be(1);

    [Then("the updated command should be printf")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_AStepCanBeEdited() => useCase.Case("Updated").SecondCommand.Should().Be("printf");

    [Then("the adding should be dirty")]
    [Trait("UAC", "08"), Fact]
    public void UAC08_AnEditMarksTheDocumentDirty() => useCase.Case("WithBoth").IsDirty.Should().Be(true);

    [Then("the opened should be clean")]
    [Trait("UAC", "09"), Fact]
    public void UAC09_AFreshlyOpenedDocumentIsClean() => useCase.Case("Opened").IsDirty.Should().Be(false);

    [Then("the invalid can save should be false")]
    [Trait("UAC", "10"), Fact]
    public void UAC10_ACommandStepWithoutACommandRefusesSaving() => useCase.Case("Invalid").CanSave.Should().Be(false);

    [Then("the invalid refusal should be present")]
    [Trait("UAC", "11"), Fact]
    public void UAC11_TheRefusalExplainsItself() => useCase.Case("Invalid").SaveRefusal.Should().Contain("command");

    [Then("the unknown can save should be false")]
    [Trait("UAC", "12"), Fact]
    public void UAC12_AnUnknownStepTypeRefusesSaving() => useCase.Case("Unknown").CanSave.Should().Be(false);

    [Then("the empty can save should be false")]
    [Trait("UAC", "13"), Fact]
    public void UAC13_AnEmptyWorkflowRefusesSaving() => useCase.Case("Empty").CanSave.Should().Be(false);
}
#endif