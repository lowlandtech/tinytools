#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys;

/// <summary>
/// A diagnostic for the box itself: does the API it boots actually answer, and does the app it
/// boots actually reach that API?
///
/// Both the CRUD journeys and the browser flow depend on this, and a failure here explains a
/// timeout much more directly than a browser error does.
/// </summary>
[Trait(Spec.SPEC, "3353")]
[Trait(Spec.SC, "03")]
[UserStory("03", "The box boots an API the app can reach")]
public sealed class SC03_BoxIsReachable : IClassFixture<UseCases.BoxProbeUseCase>
{
    private readonly UseCases.BoxProbeUseCase useCase;

    public SC03_BoxIsReachable(UseCases.BoxProbeUseCase useCase)
    {
        this.useCase = useCase;
    }

    [Given("a box that booted the api and the app")]
    private void Given() => useCase.Results["Given"] = true;

    [When("both hosts are asked for their template pages")]
    private void When() => useCase.Results["When"] = true;

    [Then("the api status should be 200")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheApiAnswers() => useCase.Results["ApiStatus"].Should().Be(200);

    [Then("the app status should be 200")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheAppAnswers() => useCase.Results["AppStatus"].Should().Be(200);

    [Then("the page body should be recorded")]
    [Trait("UAC", "00"), Fact]
    public void UAC00_PageBody() => ((int)useCase.Results["ScriptLength"]!).Should().BeGreaterThan(0);

    [Then("the app reached the api flag should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TheAppReachedTheApi() => useCase.Results["AppReachedApi"].Should().Be(true);
}
#endif