#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US19.WorkflowApi.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US19.WorkflowApi;

/// <summary>
/// The workflow API is a data store for versioned definitions.
///
/// Each fact observes one recorded response, so a broken rule names itself instead of reporting "the API is wrong".
/// </summary>
[Trait(Spec.SPEC, "3361")]
[Trait(Spec.SC, "01")]
[UserStory("01", "A workflow definition is stored and served as versioned data")]
public sealed class SC01_WorkflowApi : IClassFixture<WorkflowApiUseCase>
{
    private readonly WorkflowApiUseCase useCase;

    public SC01_WorkflowApi(WorkflowApiUseCase useCase) => this.useCase = useCase;

    [Given("a running Tinytools API with an authorised client")]
    [When("a workflow is created, versioned and read back")]
    [Then("each response should be recorded")]
    private void Given() => useCase.Cases["Given"] = true;

    [Then("the create status should be 201")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_CreatingAWorkflowSucceeds() => useCase.Case<int>("CreateStatus").Should().Be(201);

    [Then("the list contains should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheWorkflowIsListed() => useCase.Case<bool>("ListContains").Should().Be(true);

    [Then("the step count should be 2")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_BothStepsRoundTrip() => useCase.Case<int>("StepCount").Should().Be(2);

    [Then("the template fields should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_TemplateStepFieldsSurvive() => useCase.Case<bool>("TemplateFields").Should().Be(true);

    [Then("the command fields should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_CommandStepFieldsSurvive() => useCase.Case<bool>("CommandFields").Should().Be(true);

    [Then("the variables should be true")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_VariablesSurvive() => useCase.Case<bool>("Variables").Should().Be(true);

    [Then("the append status should be 201")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_AppendingAVersionSucceeds() => useCase.Case<int>("AppendStatus").Should().Be(201);

    [Then("the first version unchanged should be true")]
    [Trait("UAC", "08"), Fact]
    public void UAC08_AnEarlierVersionIsImmutable() => useCase.Case<bool>("FirstVersionUnchanged").Should().Be(true);

    [Then("the default moved to second should be true")]
    [Trait("UAC", "09"), Fact]
    public void UAC09_TheDefaultMovesToTheChosenVersion() => useCase.Case<bool>("DefaultMovedToSecond").Should().Be(true);

    [Then("the only one default should be true")]
    [Trait("UAC", "10"), Fact]
    public void UAC10_ExactlyOneVersionIsDefault() => useCase.Case<bool>("OnlyOneDefault").Should().Be(true);

    [Then("the default cleared should be true")]
    [Trait("UAC", "11"), Fact]
    public void UAC11_TheDefaultCanBeCleared() => useCase.Case<bool>("DefaultCleared").Should().Be(true);

    [Then("the unknown type status should be 400")]
    [Trait("UAC", "12"), Fact]
    public void UAC12_AnUnknownStepTypeIsRefused() => useCase.Case<int>("UnknownTypeStatus").Should().Be(400);

    [Then("the missing command status should be 400")]
    [Trait("UAC", "13"), Fact]
    public void UAC13_ACommandStepWithoutACommandIsRefused() => useCase.Case<int>("MissingCommandStatus").Should().Be(400);

    [Then("the no steps status should be 400")]
    [Trait("UAC", "14"), Fact]
    public void UAC14_AWorkflowWithoutStepsIsRefused() => useCase.Case<int>("NoStepsStatus").Should().Be(400);

    [Then("the refusals persisted nothing should be true")]
    [Trait("UAC", "15"), Fact]
    public void UAC15_ARefusedPayloadPersistsNothing() => useCase.Case<bool>("RefusalsPersistedNothing").Should().Be(true);

    [Then("the workflow routes require policy should be true")]
    [Trait("UAC", "16"), Fact]
    public void UAC16_EveryRouteRequiresTheApiKeyPolicy() => useCase.Case<bool>("WorkflowRoutesRequirePolicy").Should().Be(true);
}
#endif
