#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US20.WorkflowAuthoring.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US20.WorkflowAuthoring;

/// <summary>
/// Workflows are reachable and can be created from the UI.
///
/// The report was that the home page offered no Workflows entry. Behind it were two larger gaps: no route for
/// workflows to live at, and no control that could create one. Each of these would have left the feature
/// unreachable, so each is observed.
/// </summary>
[Trait(Spec.SPEC, "3362")]
[Trait(Spec.SC, "04")]
[UserStory("04", "A workflow is reachable from the home page and can be created")]
public sealed class SC04_WorkflowsReachable : IClassFixture<WorkflowReachableUseCase>
{
    private readonly WorkflowReachableUseCase useCase;

    public SC04_WorkflowsReachable(WorkflowReachableUseCase useCase) => this.useCase = useCase;

    [Given("the app home page")]
    [When("a workflow is created from the workflows page")]
    [Then("each observation should be recorded")]
    private void Given() => useCase.Results["Given"] = true;

    [Then("the home links workflows should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheHomePageNamesWorkflows() => useCase.Results["HomeLinksWorkflows"].Should().Be(true);

    [Then("the nav links workflows should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheNavNamesWorkflows() => useCase.Results["NavLinksWorkflows"].Should().Be(true);

    [Then("the workflows page reached should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_WorkflowsHasARealRoute() => useCase.Results["WorkflowsPageReached"].Should().Be(true);

    [Then("the created and opened should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_AWorkflowCanBeCreatedFromTheUI() => useCase.Results["CreatedAndOpened"].Should().Be(true);

    [Then("the created name should be exact")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_TheCreatedWorkflowIsOpened() => useCase.Results["CreatedName"].Should().Be("FromThePage");

    [Then("the persisted count should be 1")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_TheWorkflowPersists() => useCase.Results["PersistedCount"].Should().Be(1);
}
#endif
