#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage;

[Trait(Spec.SPEC, "3316")]
[Trait(Spec.SC, "05")]
[UserStory("02", "A user dismisses the templates command menu")]
public sealed class SC05_CommandMenuEscape : IClassFixture<VersionEditorTabsUseCase>
{
    private readonly VersionEditorTabsUseCase useCase;

    public SC05_CommandMenuEscape(VersionEditorTabsUseCase useCase)
    {
        this.useCase = useCase;
        useCase.RunOnceAsync(GivenAsync, WhenAsync).GetAwaiter().GetResult();
    }

    [Given("the templates page is open with the command bar")]
    private async Task GivenAsync()
    {
        await useCase.Page.GotoAsync($"{useCase.AppAddress}/templates");
        await useCase.CircuitConnected.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await useCase.Page.Locator("[data-slot='card']").First.WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Visible });
        await useCase.Page.Locator("[data-slot='scope']").WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Visible });
    }

    [When("the user opens the menu and presses Escape from the trigger and search input")]
    private async Task WhenAsync()
    {
        var scope = useCase.Page.Locator("[data-slot='scope']");
        var search = useCase.Page.Locator("[data-slot='search']");
        var menu = useCase.Page.Locator("[data-slot='command-menu']");
        var templateCountBefore = await useCase.Page.Locator("[data-slot='card']").CountAsync();
        await scope.ClickAsync();
        await menu.WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Visible });
        await scope.PressAsync("Escape");
        await menu.WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Hidden });
        useCase.Results["ScopeEscapeClosed"] = await menu.CountAsync() == 0
            && await scope.GetAttributeAsync("aria-expanded") == "false";
        await scope.ClickAsync();
        await menu.WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Visible });
        await search.FillAsync("no matching template");
        await useCase.Page.WaitForFunctionAsync("() => document.querySelector('[data-slot=\"scope\"]')?.textContent?.trim() === 'New template'");
        var inputMenuOpened = await menu.CountAsync() == 1;
        await search.PressAsync("Escape");
        await menu.WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Hidden });
        useCase.Results["InputEscapeClosed"] = inputMenuOpened && await menu.CountAsync() == 0;
        useCase.Results["SearchAfterEscape"] = await search.InputValueAsync();
        useCase.Results["ActiveCommandAfterEscape"] = (await scope.TextContentAsync())?.Trim();
        await search.FillAsync(string.Empty);
        await useCase.Page.Locator("[data-slot='card']").First.WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Visible });
        useCase.Results["TemplateCountUnchanged"] = await useCase.Page.Locator("[data-slot='card']").CountAsync() == templateCountBefore;
        useCase.Results["SearchAndCountPreserved"] = (string)useCase.Results["SearchAfterEscape"]! == "no matching template"
            && (string)useCase.Results["ActiveCommandAfterEscape"]! == "New template"
            && (bool)useCase.Results["TemplateCountUnchanged"]!;
    }

    [Then("Result.ScopeEscapeClosed should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_EscapeFromScopeTriggerClosesTheMenu() => useCase.Results["ScopeEscapeClosed"].Should().Be(true);

    [Then("Result.InputEscapeClosed should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_EscapeFromSearchInputClosesTheMenu() => useCase.Results["InputEscapeClosed"].Should().Be(true);

    [Then("Result.SearchAndCountPreserved should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_EscapePreservesTheCurrentSearchWithoutCreatingAnything() => useCase.Results["SearchAndCountPreserved"].Should().Be(true);
}
#endif
