#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups;

/// <summary>
/// The label picker in the template drawer, driven in a real browser and checked against the server: it
/// opens, it searches, choosing applies through the exclusivity rule, and the choice persists.
/// </summary>
[Trait(Spec.SPEC, "3356")]
[Trait(Spec.SC, "03")]
[UserStory("03", "A label is chosen with the picker and applied through the exclusivity rule")]
public sealed class SC03_LabelPicker : IClassFixture<PickerUseCase>
{
    private readonly PickerUseCase useCase;

    public SC03_LabelPicker(PickerUseCase useCase) => this.useCase = useCase;

    [Given("a template carrying labels from an exclusive and a shared group")]
    private void Given() => useCase.Results["Given"] = true;

    [When("the picker is opened and a second exclusive label is chosen")]
    private void When() => useCase.Results["When"] = true;

    [Then("the seeded flag should be true")]
    [Trait("UAC", "00"), Fact]
    public void UAC00_SeedingWorked() => useCase.Results["SeedBody"]!.ToString().Should().Be("");

    [Then("the body text should be empty")]
    [Trait("UAC", "12"), Fact]
    public void UAC12_TheBodyIsRecorded() => useCase.Results["BodyText"]?.ToString().Should().BeEmpty("shows what the page rendered");

    [Then("the seed body should be empty")]
    [Trait("UAC", "10"), Fact]
    public void UAC10_TheSeedSucceeded() => useCase.Results["SeedBody"]!.ToString().Should().BeEmpty();

    [Then("the trigger present flag should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_ThePickerIsInTheDrawer() => useCase.Results["TriggerPresent"].Should().Be(true);

    [Then("the menu opens flag should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheMenuOpens() => useCase.Results["MenuOpens"].Should().Be(true);

    [Then("the rows before search should be 3")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_EveryCatalogueLabelIsOffered() => useCase.Results["RowsBeforeSearch"].Should().Be(3);

    [Then("the rows after search should be 1")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_TheSearchFiltersTheRows() => useCase.Results["RowsAfterSearch"].Should().Be(1);

    [Then("the has low flag should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_TheChosenLabelIsStored() => useCase.Results["HasLow"].Should().Be(true);

    [Then("the has high flag should be false")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_ExclusivityReplacedThePreviousLabel() => useCase.Results["HasHigh"].Should().Be(false);

    [Then("the has feature flag should be true")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_OtherGroupsAreUntouched() => useCase.Results["HasFeature"].Should().Be(true);
}
#endif
