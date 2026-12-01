#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups;

/// <summary>
/// The template command bar offers the action its selection makes available: New version appears in the menu when
/// a template is selected, and Search when none is. The row carries the Enter shortcut it is bound to and creates
/// a version when clicked.
/// </summary>
[Trait(Spec.SPEC, "3356")]
[Trait(Spec.SC, "09")]
[UserStory("09", "The template command bar offers New version for the selected template")]
public sealed class SC09_TemplateCommandBar : IClassFixture<TemplateMenuUseCase>
{
    private readonly TemplateMenuUseCase useCase;

    public SC09_TemplateCommandBar(TemplateMenuUseCase useCase) => this.useCase = useCase;

    [Given("the templates screen is open with one template")]
    private void Given() => useCase.Results["Given"] = true;

    [When("the command bar menu is opened with and without a selection")]
    private void When() => useCase.Results["When"] = true;

    [Then("the search row without selection should be 1")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_SearchIsOfferedWithNoSelection() => useCase.Results["SearchRowWithoutSelection"].Should().Be(1);

    [Then("the new version without selection should be 0")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_NewVersionIsHiddenWithNoSelection() => useCase.Results["NewVersionWithoutSelection"].Should().Be(0);

    [Then("the new version with selection should be 1")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_NewVersionAppearsWithASelection() => useCase.Results["NewVersionWithSelection"].Should().Be(1);

    [Then("the search row with selection should be 0")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_SearchGivesWayToTheAction() => useCase.Results["SearchRowWithSelection"].Should().Be(0);

    [Then("the shows shortcut should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_TheRowShowsItsShortcut() => useCase.Results["ShowsShortcut"].Should().Be(true);

    [Then("the versions after should contain two")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_TheRowCreatesAVersion() => useCase.Results["VersionsAfter"]!.ToString().Should().Contain("2 versions");
}
#endif