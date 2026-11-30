#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups;

/// <summary>
/// Authoring a label from the command bar: pick the group, type a name, press Enter. The menu is searchable, the
/// per-group add button is gone because the command bar is the way, and exclusivity is a switch.
/// </summary>
[Trait(Spec.SPEC, "3356")]
[Trait(Spec.SC, "06")]
[UserStory("06", "A label is authored from the command bar")]
public sealed class SC06_LabelAuthoring : IClassFixture<LabelAuthoringUseCase>
{
    private readonly LabelAuthoringUseCase useCase;

    public SC06_LabelAuthoring(LabelAuthoringUseCase useCase) => this.useCase = useCase;

    [Given("the labels screen is open with one group")]
    private void Given() => useCase.Results["Given"] = true;

    [When("a group is selected and a name is typed with Enter")]
    private void When() => useCase.Results["When"] = true;

    [Then("the scope names the group should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheScopeNamesTheSelectedGroup() => useCase.Results["ScopeNamesTheGroup"].Should().Be(true);

    [Then("the non match rows should be 0")]
    [Trait("UAC", "12"), Fact]
    public void UAC12_NonMatchingGroupsAreHidden() => useCase.Results["NonMatchRows"].Should().Be(0);

    [Then("the menu open for non match should be true")]
    [Trait("UAC", "13"), Fact]
    public void UAC13_TheMenuStaysOpenWhileFiltering() => useCase.Results["MenuOpenForNonMatch"].Should().Be(true);

    [Then("the menu still open should be true")]
    [Trait("UAC", "11"), Fact]
    public void UAC11_TheMenuStaysOpen() => useCase.Results["MenuStillOpen"].Should().Be(true);

    [Then("the menu offers group should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheMenuOffersTheGroups() => useCase.Results["MenuOffersGroup"].Should().Be(true);

    [Then("the search keeps match should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TheMenuIsSearchable() => useCase.Results["SearchKeepsMatch"].Should().Be(true);

    [Then("the search hides non match should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_TheSearchHidesNonMatches() => useCase.Results["NonMatchRows"].Should().Be(0);

    [Then("the enter added label should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_EnterAddsTheTypedLabel() => useCase.Results["EnterAddedLabel"].Should().Be(true);

    [Then("the input cleared should be true")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_TheInputIsClearedAfterAdding() => useCase.Results["InputCleared"].Should().Be(true);

    [Then("the no per group add button should be true")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_ThePerGroupAddButtonIsGone() => useCase.Results["NoPerGroupAddButton"].Should().Be(true);

    [Then("the exclusive is switch should be true")]
    [Trait("UAC", "08"), Fact]
    public void UAC08_ExclusivityIsASwitch() => useCase.Results["ExclusiveIsSwitch"].Should().Be(true);

    [Then("the exclusive starts off should be true")]
    [Trait("UAC", "09"), Fact]
    public void UAC09_TheSwitchStartsOff() => useCase.Results["ExclusiveStartsOff"].Should().Be(true);

    [Then("the exclusive toggles on should be true")]
    [Trait("UAC", "10"), Fact]
    public void UAC10_TheSwitchToggles() => useCase.Results["ExclusiveTogglesOn"].Should().Be(true);
}
#endif
