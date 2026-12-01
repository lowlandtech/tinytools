#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US18.VersionLifecycle;

/// <summary>
/// The version panel's order and its label editor.
///
/// Default must be the last section on the panel and a switch; the label section must show the catalogue inline
/// rather than behind a trigger, filter it, and create-and-apply from its field.
/// </summary>
[Trait(Spec.SPEC, "3360")]
[Trait(Spec.SC, "06")]
[UserStory("06", "Default sits last and labels are edited inline")]
public sealed class SC06_PanelAndLabels : IClassFixture<PanelLabelEditorUseCase>
{
    private readonly PanelLabelEditorUseCase useCase;

    public SC06_PanelAndLabels(PanelLabelEditorUseCase useCase) => this.useCase = useCase;

    [Given("a seeded template is open in the drawer")]
    [When("the panel is measured and a label is created from the field")]
    [Then("each result should be captured")]
    private void Given() => useCase.Results["Given"] = true;

    [Then("the default is switch should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_DefaultIsASwitch() => useCase.Results["DefaultIsSwitch"].Should().Be(true);

    [Then("the default is last section should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_DefaultIsTheLastSection() => useCase.Results["DefaultIsLastSection"].Should().Be(true);


    // UAC04 is retired: it asserted the label picker was absent, which was a regression rather than a decision.
    // SPEC3356's picker is a delivered feature and is restored; its own facts cover it.

    [Then("the catalogue inline should be 1")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TheCatalogueIsInline() => useCase.Results["CatalogueInline"].Should().Be(1);

    [Then("the options after no match should be 0")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_TheFieldFiltersTheCatalogue() => useCase.Results["OptionsAfterNoMatch"].Should().Be(0);

    [Then("the created and applied should be true")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_TheFieldCreatesAndApplies() => useCase.Results["CreatedAndApplied"].Should().Be(true);
}
#endif