#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Core.Entities;
using LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage.UseCases;
using System.Net.Http.Json;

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
        for (var index = 1; index <= 10; index++)
            template.Versions.Add(new TemplateVersion { Id = Guid.NewGuid(), TemplateId = template.Id, Name = $"v{index}", IsActive = index == 1, Content = $"class ${{Context.Model.Name}} // v{index}", Json = $$"""{"Name":"Order{{index}}"}""", Text = $"class Order{index}" });
        using var response = await useCase.Box.ApiClient().PostAsJsonAsync("/api/templates", template);
        response.EnsureSuccessStatusCode();
        useCase.TemplateId = template.Id;
        await useCase.Page.GotoAsync($"{useCase.AppAddress}/templates");
        await useCase.CircuitConnected.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Task.Delay(250);
        await useCase.Page.Locator($"[data-template-id='{template.Id}']").WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Visible });
    }

    [When("the user pages versions, changes the default and creates a version")]
    private async Task WhenAsync()
    {
        var page = useCase.Page;
        await page.Locator($"[data-template-id='{useCase.TemplateId}'] [data-slot='edit']").ClickAsync();
        await page.Locator("[data-slot='version-pager']").WaitForAsync(new() { Timeout = 5000 });
        var firstPage = await page.Locator("[data-slot='version-pager-text']").InnerTextAsync();
        await page.Locator("[data-slot='version-next']").ClickAsync(); await useCase.WaitForPageAsync("2 / 2");
        var secondPage = await page.Locator("[data-slot='version-pager-text']").InnerTextAsync();
        var names = await page.Locator("[data-version-name]").EvaluateAllAsync<string[]>("items => items.map(item => item.getAttribute('data-version-name'))");
        await page.Locator("[data-version-name='v10']").ClickAsync();
        var defaultSwitch = page.Locator("[data-slot='version-default']");
        await defaultSwitch.ClickAsync(); await useCase.WaitForDefaultAsync(true);
        var versions = (await useCase.Box.ReadAllAsync()).Single(template => template.Id == useCase.TemplateId).Versions;
        useCase.Results["DefaultWhenEnabled"] = $"{versions.Single(version => version.IsActive).Name},{(await defaultSwitch.IsCheckedAsync()).ToString().ToLowerInvariant()}";
        useCase.Results["EnabledDefaultCount"] = versions.Count(version => version.IsActive);
        await defaultSwitch.ClickAsync(); await useCase.WaitForDefaultAsync(false);
        useCase.Results["ClearedDefaultCount"] = (await useCase.Box.ReadAllAsync()).Single(template => template.Id == useCase.TemplateId).Versions.Count(version => version.IsActive);
        await page.Locator("[data-slot='version-previous']").ClickAsync(); await useCase.WaitForPageAsync("1 / 2");
        var returned = await page.Locator("[data-slot='version-pager-text']").InnerTextAsync();
        await page.Locator("[data-slot='version-next']").ClickAsync(); await useCase.WaitForPageAsync("2 / 2");
        await page.Locator("[data-version-name='v10']").ClickAsync();
        await page.Locator("[data-slot='version-create']").ClickAsync();
        await page.Locator("[data-version-name='v11']").WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Visible });
        var created = (await useCase.Box.ReadAllAsync()).Single(template => template.Id == useCase.TemplateId).Versions.Single(version => version.Name == "v11");
        useCase.Results["NewName"] = created.Name;
        useCase.Results["NewIsDefault"] = created.IsActive;
        var content = await page.Locator("[data-slot='version-content']").InputValueAsync();
        await page.Locator("[data-slot='editor-tab-text']").ClickAsync();
        var text = await page.Locator("[data-slot='version-text']").InputValueAsync();
        await page.Locator("[data-slot='editor-tab-data']").ClickAsync();
        var data = await page.Locator("[data-slot='version-data']").InputValueAsync();
        useCase.Results["CreatedEditorMatchesSource"] = content == created.Content && text == created.Text && data == created.Json;
        useCase.Results["VersionPageNavigationWorked"] = firstPage.Contains("1 / 2", StringComparison.Ordinal) && secondPage.Contains("2 / 2", StringComparison.Ordinal) && names.SequenceEqual(["v10"]) && returned.Contains("1 / 2", StringComparison.Ordinal);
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
}
#endif
