#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage;

[Trait(Spec.SPEC, "3316")]
[Trait(Spec.SC, "02")]
[UserStory("02", "A user edits a template version")]
public sealed class SC02_VersionEditorTabs : IClassFixture<VersionEditorTabsUseCase>
{
    private readonly VersionEditorTabsUseCase useCase;

    public SC02_VersionEditorTabs(VersionEditorTabsUseCase useCase)
    {
        this.useCase = useCase;
        useCase.RunOnceAsync(GivenAsync, WhenAsync).GetAwaiter().GetResult();
    }

    [Given("the templates page is open with a seeded version")]
    private async Task GivenAsync()
    {
        await useCase.Page.GotoAsync($"{useCase.AppAddress}/templates");
        await useCase.CircuitConnected.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await useCase.Page.Locator("[data-slot='card']").First.WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Visible });
    }

    [When("the user opens the version and selects each editor tab")]
    private async Task WhenAsync()
    {
        await useCase.Page.Locator("[data-slot='card']").First.ClickAsync();
        await useCase.Page.Locator("[data-slot='version-editor']").WaitForAsync();
        useCase.Results["TabLabels"] = await useCase.Page.Locator("[role='tab']").AllTextContentsAsync();
        useCase.Results["ContentValue"] = await useCase.Page.Locator("[data-slot='version-content']").InputValueAsync();
        await useCase.Page.Locator("[data-slot='editor-tab-text']").ClickAsync();
        useCase.Results["TextValue"] = await useCase.Page.Locator("[data-slot='version-text']").InputValueAsync();
        await useCase.Page.Locator("[data-slot='editor-tab-data']").ClickAsync();
        useCase.Results["DataValue"] = await useCase.Page.Locator("[data-slot='version-data']").InputValueAsync();
    }

    [Then("Result.TabLabels should have count 3")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_VersionEditorHasThreeTabs() => ((IReadOnlyList<string>)useCase.Results["TabLabels"]!).Should().HaveCount(3);

    [Then("Result.ContentValue should contain \"Context.Model.Name\"")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_ContentTabShowsVersionContent() => ((string)useCase.Results["ContentValue"]!).Should().Contain("Context.Model.Name");

    [Then("Result.TextValue should be \"class Order\"")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TextTabShowsExpectedText() => ((string)useCase.Results["TextValue"]!).Should().Be("class Order");

    [Then("Result.DataValue should contain \"Name\"")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_DataTabShowsVersionData() => ((string)useCase.Results["DataValue"]!).Should().Contain("Name");
}
#endif
