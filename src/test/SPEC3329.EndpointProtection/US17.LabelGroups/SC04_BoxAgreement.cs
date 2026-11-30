#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups;

/// <summary>
/// The box's API and the app it boots must see the same data. When they do not, a journey seeds a template
/// and the browser shows an empty list, which is exactly what the picker test hit.
/// </summary>
[Trait(Spec.SPEC, "3356")]
[Trait(Spec.SC, "04")]
[UserStory("04", "The seeded API and the app the browser drives share one library")]
public sealed class SC04_BoxAgreement : IClassFixture<BoxAgreementUseCase>
{
    private readonly BoxAgreementUseCase useCase;

    public SC04_BoxAgreement(BoxAgreementUseCase useCase) => this.useCase = useCase;

    [Given("a box with one seeded template")]
    private void Given() => useCase.Results["Given"] = true;

    [When("the API and the app are each asked for the list")]
    private void When() => useCase.Results["When"] = true;

    [Then("the api count should be 1")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheApiHoldsTheSeed() => useCase.Results["ApiCount"].Should().Be(1);

    [Then("the app shows agreement should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheAppSeesTheSeed() => useCase.Results["AppShowsAgreement"].Should().Be(true);

    [Then("the app shows empty should be false")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TheAppIsNotEmpty() => useCase.Results["AppShowsEmpty"].Should().Be(false);
}
#endif
