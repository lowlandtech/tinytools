#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups;

/// <summary>
/// The labels screen in a real browser: the empty state teaches the model, and a group row carries the type,
/// exclusivity, default and formula with its labels nested beneath it.
/// </summary>
[Trait(Spec.SPEC, "3356")]
[Trait(Spec.SC, "02")]
[UserStory("02", "The labels screen teaches the model and edits groups with their labels")]
public sealed class SC02_LabelsScreen : IClassFixture<LabelsCaptureUseCase>
{
    private readonly LabelsCaptureUseCase useCase;

    public SC02_LabelsScreen(LabelsCaptureUseCase useCase) => this.useCase = useCase;

    [Given("the labels screen is open with no groups")]
    private void Given() => useCase.Results["Given"] = true;

    [When("a group and a label are created")]
    private void When() => useCase.Results["When"] = true;

    [Then("the empty teaches flag should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheEmptyStateTeaches() => useCase.Results["EmptyTeachesModel"].Should().Be(true);

    [Then("the group appeared flag should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_AGroupCanBeCreated() => useCase.Results["GroupAppeared"].Should().Be(true);

    [Then("the label appeared flag should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_ALabelCanBeCreated() => useCase.Results["LabelAppeared"].Should().Be(true);

    [Then("the group type flag should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_TheGroupRowCarriesItsType() => useCase.Results["GroupHasType"].Should().Be(true);

    [Then("the group formula flag should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_TheGroupRowCarriesItsFormula() => useCase.Results["GroupHasFormula"].Should().Be(true);

    [Then("the group exclusive flag should be true")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_TheGroupRowCarriesExclusivity() => useCase.Results["GroupHasExclusiveToggle"].Should().Be(true);

    [Then("the group value should be exact")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_TheGroupValueIsComputed() => useCase.Results["GroupHasValue"].Should().Be("1pts");

    [Then("the label colour flag should be true")]
    [Trait("UAC", "08"), Fact]
    public void UAC08_TheLabelRowCarriesItsColour() => useCase.Results["LabelHasColor"].Should().Be(true);

    [Then("the label value flag should be true")]
    [Trait("UAC", "09"), Fact]
    public void UAC09_TheLabelRowCarriesItsValue() => useCase.Results["LabelHasValue"].Should().Be(true);
}
#endif
