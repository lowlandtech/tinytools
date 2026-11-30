#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys;

/// <summary>
/// The five template operations work, proven in a real browser and then checked against the server.
///
/// Each fact reads a result the journey recorded, so nothing here re-drives the browser. The
/// journeys assert server state as well as page state: a store that updates itself while the server
/// disagrees is the failure mode this is built to catch.
/// </summary>
[Trait(Spec.SPEC, "3353")]
[Trait(Spec.SC, "01")]
[UserStory("01", "A user can create, edit, delete, validate and render a template")]
public sealed class SC01_CrudJourneys : IClassFixture<CrudJourneyUseCase>
{
    private readonly CrudJourneyUseCase useCase;

    public SC01_CrudJourneys(CrudJourneyUseCase useCase)
    {
        this.useCase = useCase;
    }

    [Given("the box is booted and the browser is ready")]
    private void Given() => useCase.Results["Given"] = useCase.Results.ContainsKey("AppAddress");

    [When("every template operation has been driven in the browser")]
    private void When() => useCase.Results["When"] = true;

    [Then("the skipped reason should be empty")]
    [Trait("UAC", "00"), Fact]
    public void UAC00_BrowsersAreAvailable() => SkipReason().Should().BeEmpty();

    private string SkipReason() =>
        (string?)useCase.Results.GetValueOrDefault("SkipReason") ?? string.Empty;

    [Then("the create form visible flag should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_CreateFormAppears() => useCase.Results["CreateFormVisible"].Should().Be(true);

    [Then("the created on server flag should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_CreatePersistsToTheServer() => useCase.Results["CreatedOnServer"].Should().Be(true);

    [Then("the render ok flag should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_RenderSucceeds() => useCase.Results["RenderOk"].Should().Be(true);

    [Then("the rendered output should be exact")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_RenderProducesTheExpectedText() => useCase.Results["RenderedOutput"].Should().Be("Hello Ada");

    [Then("the version json should be present")]
    [Trait("UAC", "12"), Fact]
    public void UAC12_VersionHasJson() => useCase.Results["VersionJson"]!.ToString().Should().Be("""{"Name":"Ada"}""");


    [Then("the validate ok flag should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_ValidateSucceeds() => useCase.Results["ValidateOk"].Should().Be(true);

    [Then("the validated state should be true")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_ValidateAcceptsTheVersion() => useCase.Results["ValidatedState"].Should().Be(true);

    [Then("the delete ok flag should be true")]
    [Trait("UAC", "09"), Fact]
    public void UAC09_DeleteSucceeds() => useCase.Results["DeleteOk"].Should().Be(true);

    [Then("the deleted on server flag should be true")]
    [Trait("UAC", "10"), Fact]
    public void UAC10_DeletePersistsToTheServer() => useCase.Results["DeletedOnServer"].Should().Be(true);

    [Then("the workspace loaded flag should be true")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_WorkspaceOpensForEditing() => useCase.Results["WorkspaceLoaded"].Should().Be(true);

    [Then("the delete reachable flag should be true")]
    [Trait("UAC", "08"), Fact]
    public void UAC08_DeleteIsReachable() => useCase.Results["DeleteReachable"].Should().Be(true);
}
#endif