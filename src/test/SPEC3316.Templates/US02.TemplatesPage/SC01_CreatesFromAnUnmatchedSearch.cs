#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage.UseCases;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage;

[Trait(Spec.SPEC, "3316")]
[Trait(Spec.SC, "01")]
[UserStory("02", "A user creates a template from the templates page")]
public sealed class SC01_CreatesFromAnUnmatchedSearch : IClassFixture<WorkspaceHarness>, IClassFixture<TemplatesPageUseCase>
{
    private readonly WorkspaceHarness harness;
    private readonly TemplatesPageUseCase useCase;

    public SC01_CreatesFromAnUnmatchedSearch(WorkspaceHarness harness, TemplatesPageUseCase useCase)
    {
        this.harness = harness;
        this.useCase = useCase;
        useCase.RunOnce(Given, When);
    }

    [Given("the templates page has one template")]
    private void Given()
    {
        useCase.Cases["InitialCount"] = harness.Library.ListAsync().GetAwaiter().GetResult().Count;
    }

    [When("the user searches for a name with no match and presses Enter")]
    private void When()
    {
        var templates = harness.Library.ListAsync().GetAwaiter().GetResult();
        harness.WorkspaceStore.Dispatch(new LowlandTech.TinyTools.Frontend.Features.Templates.Workspace.WorkspaceLoaded(templates, []));
        harness.WorkspaceStore.Dispatch(new LowlandTech.TinyTools.Frontend.Features.Templates.Workspace.WorkspaceSearchChanged("New idea"));
        useCase.Cases["ActiveCommand"] = harness.WorkspaceStore.State.ActiveCommand;
        new LowlandTech.TinyTools.Frontend.Features.Templates.Workspace.TemplatesWorkspaceStore.Effects(harness.Library)
            .CreateAsync(harness.WorkspaceStore, harness.WorkspaceStore.State.Search, string.Empty, "{}", string.Empty)
            .GetAwaiter().GetResult();
        useCase.Cases["CreatedNames"] = harness.Library.ListAsync().GetAwaiter().GetResult().Select(template => template.Name).ToArray();
    }

    [Then("Result.ActiveCommand should be NewTemplate")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_UnmatchedSearchSwitchesToNewTemplate() => ((string)useCase.Cases["ActiveCommand"]!).Should().Be("New template");

    [Then("Result.CreatedNames should contain \"New idea\"")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_EnterCreatesTheTemplateWithTheQueryAsItsName() => ((string[])useCase.Cases["CreatedNames"]!).Should().Contain("New idea");

}
#endif
