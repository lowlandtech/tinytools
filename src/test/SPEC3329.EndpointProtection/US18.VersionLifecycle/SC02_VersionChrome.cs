#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle;

/// <summary>
/// The version editor's chrome in a real browser: the head's height and right-aligned actions, the panel surface,
/// the default switch and its position, and the buttons each state offers.
/// </summary>
[Trait(Spec.SPEC, "3360")]
[Trait(Spec.SC, "02")]
[UserStory("02", "The version editor head carries the actions and the panel is not a dark slab")]
public sealed class SC02_VersionChrome : IClassFixture<VersionChromeUseCase>
{
    private readonly VersionChromeUseCase useCase;

    public SC02_VersionChrome(VersionChromeUseCase useCase) => this.useCase = useCase;

    [Given("a seeded template is open in the drawer")]
    private void Given() => useCase.Results["Given"] = true;

    [When("its editor chrome is measured")]
    private void When() => useCase.Results["When"] = true;

    [Then("the head height should be 57")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheDrawerHeadIsFiftySevenPixels() => useCase.Results["HeadHeight"].Should().Be(57d);

    [Then("the toolbar height should be 57")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheColumnsAlign() => useCase.Results["ToolbarHeight"].Should().Be(57d);

    [Then("the panel background should be transparent")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TheMetadataPanelIsNotDark() => useCase.Results["PanelBackground"]!.ToString().Should().Be("rgba(0, 0, 0, 0)");

    [Then("the actions in head should be 1")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_TheActionsLiveInTheHead() => useCase.Results["ActionsInHead"].Should().Be(1);

    [Then("the actions at right should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_TheActionsAreRightAligned() => useCase.Results["ActionsAtRight"].Should().Be(true);

    [Then("the edit in new should be 1")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_NewOffersEdit() => useCase.Results["EditInNew"].Should().Be(1);

    [Then("the save in new should be 0")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_NewDoesNotOfferSave() => useCase.Results["SaveInNew"].Should().Be(0);

    [Then("the validate in new should be 0")]
    [Trait("UAC", "08"), Fact]
    public void UAC08_NewDoesNotOfferValidate() => useCase.Results["ValidateInNew"].Should().Be(0);

    [Then("the default is switch should be true")]
    [Trait("UAC", "09"), Fact]
    public void UAC09_DefaultIsASwitch() => useCase.Results["DefaultIsSwitch"].Should().Be(true);

    [Then("the default is last should be true")]
    [Trait("UAC", "10"), Fact]
    public void UAC10_DefaultIsTheLastControl() => useCase.Results["DefaultIsLast"].Should().Be(true);

    [Then("the cancel in editing should be 1")]
    [Trait("UAC", "11"), Fact]
    public void UAC11_EditingOffersCancel() => useCase.Results["CancelInEditing"].Should().Be(1);

    [Then("the save in editing should be 1")]
    [Trait("UAC", "12"), Fact]
    public void UAC12_EditingOffersSave() => useCase.Results["SaveInEditing"].Should().Be(1);

    [Then("the edit in editing should be 0")]
    [Trait("UAC", "13"), Fact]
    public void UAC13_EditingHidesEdit() => useCase.Results["EditInEditing"].Should().Be(0);
}
#endif
