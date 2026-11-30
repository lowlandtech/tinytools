#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage;

[Trait(Spec.SPEC, "3316")]
[Trait(Spec.SC, "03")]
[UserStory("02", "A user searches templates from the templates page")]
public sealed class SC03_CommandbarFillsWorkspace : IClassFixture<VersionEditorTabsUseCase>
{
    private readonly VersionEditorTabsUseCase useCase;

    public SC03_CommandbarFillsWorkspace(VersionEditorTabsUseCase useCase)
    {
        this.useCase = useCase;
        useCase.RunOnceAsync(GivenAsync, WhenAsync).GetAwaiter().GetResult();
    }

    [Given("the templates page is open with a seeded template")]
    private async Task GivenAsync()
    {
        await useCase.Page.GotoAsync($"{useCase.AppAddress}/templates");
        await useCase.CircuitConnected.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await useCase.Page.Locator("[data-slot='search']").WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Visible });
    }

    [When("the user views the command bar")]
    private async Task WhenAsync()
    {
        var toolbar = await useCase.Page.Locator(".wi-toolbar").BoundingBoxAsync() ?? throw new InvalidOperationException("The command bar has no browser bounds.");
        var command = await useCase.Page.Locator(".wi-cmd-field").BoundingBoxAsync() ?? throw new InvalidOperationException("The command field has no browser bounds.");
        var create = await useCase.Page.Locator("[data-slot='new-template']").BoundingBoxAsync() ?? throw new InvalidOperationException("The New template button has no browser bounds.");
        useCase.Results["CommandbarFillsAvailableSpace"] = command.Width > toolbar.Width / 2
            && create.X > command.X + command.Width
            && Math.Abs(create.X + create.Width - toolbar.X - toolbar.Width) < 1;
    }

    [Then("Result.CommandbarFillsAvailableSpace should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheCommandbarFillsSpaceBeforeNewTemplate() => useCase.Results["CommandbarFillsAvailableSpace"].Should().Be(true);
}
#endif
