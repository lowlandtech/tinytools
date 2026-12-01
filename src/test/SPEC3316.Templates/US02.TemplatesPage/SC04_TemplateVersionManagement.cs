#if NET10_0_OR_GREATER
using System.Net.Http.Json;
using LowlandTech.TinyTools.Core.Entities;
using LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage;

[Trait(Spec.SPEC, "3316")]
[Trait(Spec.SC, "04")]
[UserStory("02", "A user manages template versions")]
public sealed class SC04_TemplateVersionManagement : IClassFixture<VersionManagementUseCase>
{
    private readonly VersionManagementUseCase useCase;

    public SC04_TemplateVersionManagement(VersionManagementUseCase useCase)
    {
        this.useCase = useCase;
        useCase.RunOnceAsync(GivenAsync, WhenAsync).GetAwaiter().GetResult();
    }

    [Given("the templates page has a template with ten versions")]
    private async Task GivenAsync()
    {
        var template = new Template { Id = Guid.NewGuid(), Name = "Versioned template", IsActive = true };
        for (var index = 1; index <= 10; index++) template.Versions.Add(new TemplateVersion { Id = Guid.NewGuid(), TemplateId = template.Id, Name = $"v{index}", IsActive = index == 1, Content = $"class ${{Context.Model.Name}} // v{index}", Json = $$"""{"Name":"Order{{index}}"}""", Text = $"class Order{index}" });
        using var response = await useCase.Box.ApiClient().PostAsJsonAsync("/api/templates", template); response.EnsureSuccessStatusCode();
        useCase.TemplateId = template.Id;
        await useCase.Page.GotoAsync($"{useCase.AppAddress}/templates"); await useCase.CircuitConnected.Task.WaitAsync(TimeSpan.FromSeconds(10)); await Task.Delay(250);
        await useCase.Page.Locator($"[data-template-id='{template.Id}']").WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Visible });
    }

    [When("the user pages versions, changes the default and creates a version")]
    private async Task WhenAsync()
    {
        var page = useCase.Page;
        var templateCard = page.Locator($"[data-template-id='{useCase.TemplateId}']"); await templateCard.Locator(".wi-card-title").ClickAsync(); await page.Locator("[data-slot='version-pager']").WaitForAsync(new() { Timeout = 5000 }); await page.Locator("[data-slot='version-content']").WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Visible, Timeout = 5000 }); var selectedCardFeedback = await templateCard.GetAttributeAsync("data-selected") == "true" && await templateCard.EvaluateAsync<bool>("card => getComputedStyle(card).boxShadow !== 'none'");
        await templateCard.Locator(".wi-card-title").ClickAsync(); var templateDrawer = page.Locator("[data-slot='drawer']"); try { await page.Locator($"[data-template-id='{useCase.TemplateId}'][data-selected='false']").WaitForAsync(new() { Timeout = 1000 }); } catch (TimeoutException) { } var drawerCount = await templateDrawer.CountAsync(); var selectedAttribute = await templateCard.GetAttributeAsync("data-selected"); var clearedShadow = await templateCard.EvaluateAsync<string>("card => getComputedStyle(card).boxShadow"); var clearedScope = await page.Locator("[data-slot='scope']").InnerTextAsync(); var newTemplateCount = await page.Locator("[data-slot='new-template']").CountAsync(); var searchReadonly = await page.Locator("[data-slot='search']").GetAttributeAsync("readonly"); var selectionCleared = drawerCount == 0 && selectedAttribute == "false" && clearedShadow == "none" && clearedScope == "Search" && newTemplateCount == 1 && searchReadonly is null;
        if (await templateDrawer.CountAsync() > 0) await page.Locator("[data-slot='close']").ClickAsync(); await templateCard.Locator(".wi-card-title").ClickAsync(); await page.Locator("[data-slot='version-pager']").WaitForAsync(new() { Timeout = 5000 }); useCase.Results["TemplateSelectionToggles"] = selectedCardFeedback && selectionCleared;
        await page.Locator($"[data-template-id='{useCase.TemplateId}'] [data-slot='edit']").ClickAsync();
        await page.Locator("[data-slot='version-pager']").WaitForAsync(new() { Timeout = 5000 });
        useCase.Results["CommandbarVersionMode"] = await page.Locator("[data-slot='scope']").InnerTextAsync() == "New version" && await page.Locator("[data-slot='new-version']").CountAsync() == 1 && await page.Locator("[data-slot='version-create']").CountAsync() == 0 && await page.Locator("[data-slot='search']").GetAttributeAsync("readonly") is null && !await page.Locator("[data-slot='search']").IsDisabledAsync() && await page.Locator("[data-slot='search']").GetAttributeAsync("placeholder") == "Press Enter or click New version";
        var title = page.Locator("[data-slot='version-current']"); var editorBody = page.Locator("[data-slot='editor-body']"); var editorMain = page.Locator("[data-slot='editor-main']"); var metadata = page.Locator("[data-slot='metadata-panel']"); useCase.Results["EditorLayoutMatchesRequest"] = await title.InnerTextAsync() == "Versioned template:v1" && await page.GetByText("Versions", new() { Exact = true }).CountAsync() == 0 && await page.Locator(".wi-version-default-badge").CountAsync() == 0 && await title.Locator(".wi-weight").CountAsync() == 0 && await metadata.CountAsync() == 1 && await metadata.EvaluateAsync<string>("panel => getComputedStyle(panel).backgroundColor") == "rgba(0, 0, 0, 0)" && await page.Locator("[data-slot='version-default']").EvaluateAsync<bool>("control => control.closest('[data-slot=metadata-panel]') !== null") && await editorBody.CountAsync() == 1 && await editorBody.EvaluateAsync<bool>("body => { const main = document.querySelector('[data-slot=editor-main]').getBoundingClientRect(); const bodyRect = body.getBoundingClientRect(); const editor = body.querySelector('textarea').getBoundingClientRect(); return Math.abs(bodyRect.width - main.width) < 2 && editor.width > bodyRect.width * 0.9 && editor.height > main.height * 0.6; }"); useCase.Results["VersionPagerAtDrawerBottom"] = await page.Locator("[data-slot='version-pager']").EvaluateAsync<bool>("pager => Math.abs(pager.getBoundingClientRect().bottom - pager.closest('[data-slot=drawer]').getBoundingClientRect().bottom) <= 2"); useCase.Results["VersionRowsHidden"] = await page.Locator("[data-slot='version-row']").CountAsync() == 0; var firstVersionName = await title.GetAttributeAsync("data-version-name");
        var previousButton = page.Locator("[data-slot='version-previous']"); var nextButton = page.Locator("[data-slot='version-next']");
        var firstPreviousDisabled = await previousButton.IsDisabledAsync(); var firstNextDisabled = await nextButton.IsDisabledAsync(); var firstDisabledOpacity = await previousButton.EvaluateAsync<double>("button => Number.parseFloat(getComputedStyle(button).opacity)");
        var firstPage = await page.Locator("[data-slot='version-pager-text']").InnerTextAsync(); await nextButton.ClickAsync(); await useCase.WaitForPageAsync("2 / 10");
        var secondVersionName = await page.Locator("[data-slot='version-current']").GetAttributeAsync("data-version-name"); var secondPage = await page.Locator("[data-slot='version-pager-text']").InnerTextAsync();
        for (var pageIndex = 3; pageIndex <= 10; pageIndex++) { await nextButton.ClickAsync(); await useCase.WaitForPageAsync($"{pageIndex} / 10"); }
        var lastPreviousDisabled = await previousButton.IsDisabledAsync(); var lastNextDisabled = await nextButton.IsDisabledAsync(); var lastDisabledOpacity = await nextButton.EvaluateAsync<double>("button => Number.parseFloat(getComputedStyle(button).opacity)");
        var lastPage = await page.Locator("[data-slot='version-pager-text']").InnerTextAsync(); var lastVersionName = await page.Locator("[data-slot='version-current']").GetAttributeAsync("data-version-name");
        var defaultSwitch = page.Locator("[data-slot='version-default']");
        await defaultSwitch.ClickAsync(); await useCase.WaitForDefaultAsync(true);
        var versions = (await useCase.Box.ReadAllAsync()).Single(template => template.Id == useCase.TemplateId).Versions; useCase.Results["DefaultWhenEnabled"] = $"{versions.Single(version => version.IsActive).Name},{(await defaultSwitch.IsCheckedAsync()).ToString().ToLowerInvariant()}";
        useCase.Results["EnabledDefaultCount"] = versions.Count(version => version.IsActive);
        await defaultSwitch.ClickAsync(); await useCase.WaitForDefaultAsync(false);
        useCase.Results["ClearedDefaultCount"] = (await useCase.Box.ReadAllAsync()).Single(template => template.Id == useCase.TemplateId).Versions.Count(version => version.IsActive);
        await previousButton.ClickAsync(); await useCase.WaitForPageAsync("9 / 10");
        var returned = await page.Locator("[data-slot='version-pager-text']").InnerTextAsync();
        await nextButton.ClickAsync(); await useCase.WaitForPageAsync("10 / 10");
        var commandInput = page.Locator("[data-slot='search']"); var inputAccepted = await commandInput.GetAttributeAsync("readonly") is null && !await commandInput.IsDisabledAsync(); if (inputAccepted) { await commandInput.FillAsync("New version"); inputAccepted &= await commandInput.InputValueAsync() == "New version"; } useCase.Results["CommandbarInputAcceptedText"] = inputAccepted; await commandInput.PressAsync("Enter");
        await page.Locator("[data-slot='version-current'][data-version-name='v11']").WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Visible }); useCase.Results["CommandbarInputCleared"] = await commandInput.InputValueAsync() == string.Empty;
        var created = (await useCase.Box.ReadAllAsync()).Single(template => template.Id == useCase.TemplateId).Versions.Single(version => version.Name == "v11"); useCase.Results["NewName"] = created.Name; useCase.Results["NewIsDefault"] = created.IsActive;
        var content = await page.Locator("[data-slot='version-content']").InputValueAsync(); await page.Locator("[data-slot='editor-tab-text']").ClickAsync(); var text = await page.Locator("[data-slot='version-text']").InputValueAsync(); await page.Locator("[data-slot='editor-tab-data']").ClickAsync(); var data = await page.Locator("[data-slot='version-data']").InputValueAsync();
        useCase.Results["CreatedEditorMatchesSource"] = content == created.Content && text == created.Text && data == created.Json;
        useCase.Results["VersionPageNavigationWorked"] = firstPage.Contains("1 / 10", StringComparison.Ordinal) && secondPage.Contains("2 / 10", StringComparison.Ordinal) && lastPage.Contains("10 / 10", StringComparison.Ordinal) && returned.Contains("9 / 10", StringComparison.Ordinal) && firstVersionName == "v1" && secondVersionName == "v2" && lastVersionName == "v10" && firstPreviousDisabled && !firstNextDisabled && !lastPreviousDisabled && lastNextDisabled && firstDisabledOpacity < 1 && lastDisabledOpacity < 1 && (bool)useCase.Results["VersionRowsHidden"]! && (bool)useCase.Results["VersionPagerAtDrawerBottom"]!;
        await page.Locator("[data-slot='close']").ClickAsync(); await page.Locator("[data-slot='scope']").GetByText("Search", new() { Exact = true }).WaitForAsync();
        var restoredSearch = await page.Locator("[data-slot='scope']").InnerTextAsync() == "Search" && await page.Locator("[data-slot='new-template']").CountAsync() == 1 && await page.Locator("[data-slot='search']").GetAttributeAsync("readonly") is null; useCase.Results["CommandbarJourneyWorked"] = (bool)useCase.Results["CommandbarVersionMode"]! && (bool)useCase.Results["TemplateSelectionToggles"]! && (bool)useCase.Results["CommandbarInputAcceptedText"]! && (bool)useCase.Results["CommandbarInputCleared"]! && restoredSearch; useCase.Results["CommandbarJourneyDetails"] = $"versionMode={useCase.Results["CommandbarVersionMode"]}, inputAccepted={useCase.Results["CommandbarInputAcceptedText"]}, inputCleared={useCase.Results["CommandbarInputCleared"]}, selectedVisual={selectedCardFeedback}, deselected={selectionCleared}, restoredSearch={restoredSearch}";
    }

    [Then("Result.NewName should be \"v11\"")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_CreatesTheNextNumericVersion() => ((string)useCase.Results["NewName"]!).Should().Be("v11");

    [Then("Result.NewIsDefault should be false")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_NewVersionDoesNotReplaceTheDefault() => ((bool)useCase.Results["NewIsDefault"]!).Should().Be(false);
    [Then("Result.VersionPageNavigationWorked should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_PagesThroughVersionRows() => useCase.Results["VersionPageNavigationWorked"].Should().Be(true);

    [Then("Result.CreatedEditorMatchesSource should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_SelectsAndEditsTheCreatedVersion() => useCase.Results["CreatedEditorMatchesSource"].Should().Be(true);

    [Then("Result.DefaultWhenEnabled should be \"v10,true\"")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_PersistsTheSelectedDefault() => ((string)useCase.Results["DefaultWhenEnabled"]!).Should().Be("v10,true");
    [Then("Result.EnabledDefaultCount should be 1")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_EnforcesOneDefaultVersion() => ((int)useCase.Results["EnabledDefaultCount"]!).Should().Be(1);
    [Then("Result.ClearedDefaultCount should be 0")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_ClearsTheCurrentDefault() => ((int)useCase.Results["ClearedDefaultCount"]!).Should().Be(0);
    [Then("Result.CommandbarJourneyWorked should be true")]
    [Trait("UAC", "09"), Fact]
    public void UAC09_UsesTheSelectedTemplateCommand() => useCase.Results["CommandbarJourneyWorked"].Should().Be(true, (string)useCase.Results["CommandbarJourneyDetails"]!);
    [Then("Result.EditorLayoutMatchesRequest should be true")]
    [Trait("UAC", "10"), Fact]
    public void UAC10_UsesFullEditorAndLightMetadataPanel() => useCase.Results["EditorLayoutMatchesRequest"].Should().Be(true);
}
#endif