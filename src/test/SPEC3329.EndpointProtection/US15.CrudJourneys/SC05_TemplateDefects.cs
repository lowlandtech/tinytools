#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys;

/// <summary>
/// The three defects the user found by using the product, each proven in a real browser and then
/// checked against the server.
///
/// Each fact would fail against the code as it was: the form had no content field, a row click went
/// nowhere, and a create sent no idempotency key.
/// </summary>
[Trait(Spec.SPEC, "3354")]
[Trait(Spec.SC, "01")]
[UserStory("01", "A template is created whole, opened by its row, and stored exactly once")]
public sealed class SC05_TemplateDefects : IClassFixture<TemplateDefectsUseCase>
{
    private readonly TemplateDefectsUseCase useCase;

    public SC05_TemplateDefects(TemplateDefectsUseCase useCase) => this.useCase = useCase;

    [Given("the templates page is open in a real browser")]
    private void Given() => useCase.Results["Given"] = true;

    [When("a complete template is created and its row double-clicked")]
    private void When() => useCase.Results["When"] = true;

    [Then("the skipped reason should be empty")]
    [Trait("UAC", "00"), Fact]
    public void UAC00_BrowsersAreAvailable() => SkipReason().Should().BeEmpty();

    private string SkipReason() => (string?)useCase.Results.GetValueOrDefault("SkipReason") ?? string.Empty;

    [Then("the form has content field should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheFormCollectsContent() => useCase.Results["FormHasContentField"].Should().Be(true);

    [Then("the form has data field should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheFormCollectsData() => useCase.Results["FormHasDataField"].Should().Be(true);

    [Then("the form has text field should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TheFormCollectsText() => useCase.Results["FormHasTextField"].Should().Be(true);

    [Then("the created with content should be exact")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_TheTemplateWasStoredWithItsContent() => useCase.Results["CreatedWithContent"].Should().Be("Hello ${Context.Model.Name}");

    [Then("the created with data should be exact")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_TheTemplateWasStoredWithItsData() =>
        useCase.Results["CreatedWithData"]!.ToString().Should().Be("""{"Name":"Ada"}""");

    [Then("the created with text should be exact")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_TheTemplateWasStoredWithItsExpectedText() => useCase.Results["CreatedWithText"]!.ToString().Should().Be("Hello Ada");

    [Then("the count for name should be 1")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_OneSubmitCreatesOneTemplate() => useCase.Results["CountForName"].Should().Be(1);

    [Then("the navigated to workspace flag should be true")]
    [Trait("UAC", "08"), Fact]
    public void UAC08_DoubleClickNavigatesToTheWorkspace() => useCase.Results["NavigatedToWorkspace"].Should().Be(true);

    [Then("the editor opened flag should be true")]
    [Trait("UAC", "09"), Fact]
    public void UAC09_TheEditorOpensOnTheRowTemplate() => useCase.Results["EditorOpenedFromRow"]!.ToString().Should().NotBeNullOrEmpty();
}
#endif