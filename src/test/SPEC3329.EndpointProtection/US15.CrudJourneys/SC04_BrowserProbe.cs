#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys;

/// <summary>
/// Records what the browser reports for the create click, so a silent no-op becomes a named fact.
/// The assertions here are diagnostics: each one exposes a value a reader can act on.
/// </summary>
[Trait(Spec.SPEC, "3353")]
[Trait(Spec.SC, "04")]
[UserStory("04", "The browser reports why the create click does not open the form")]
public sealed class SC04_BrowserProbe : IClassFixture<BrowserProbeUseCase>
{
    private readonly BrowserProbeUseCase useCase;

    public SC04_BrowserProbe(BrowserProbeUseCase useCase)
    {
        this.useCase = useCase;
    }

    [Given("the templates page is open in a real browser")]
    private void Given() => useCase.Results["Given"] = true;

    [When("the create control is clicked")]
    private void When() => useCase.Results["When"] = true;

    [Then("the blazor global should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_BlazorLoaded() => useCase.Results["HasBlazorGlobal"].Should().Be(true);

    [Then("the button count should be 1")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheButtonExists() => useCase.Results["ButtonCount"].Should().Be(1);

    [Then("the form after click should be 1")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TheClickOpensTheForm() => useCase.Results["FormAfterClick"].Should().Be(1);

    [Then("the console should be clean")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_TheConsoleIsClean() => ((string)useCase.Results["Console"]!).Should().NotContain("pageerror");
}
#endif
