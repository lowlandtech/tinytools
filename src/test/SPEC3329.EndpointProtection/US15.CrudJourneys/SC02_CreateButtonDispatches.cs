#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Frontend.Features.Templates;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys;

/// <summary>
/// A diagnostic for the create button: does a click on "New template" reach the store at all?
///
/// This exists because the browser journey timed out waiting for the form and the source looked
/// correct. Rendering the page in bUnit and clicking the control answers the question directly:
/// either the handler fires and the state changes, or the click is being swallowed by the
/// component and the page was never wired.
/// </summary>
[Trait(Spec.SPEC, "3353")]
[Trait(Spec.SC, "02")]
[UserStory("02", "A click on the create control reaches the store")]
public sealed class SC02_CreateButtonDispatches : IClassFixture<WorkspaceHarness>, IClassFixture<LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace.UseCases.WorkspaceUseCase>
{
    private readonly WorkspaceHarness harness;
    private readonly LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace.UseCases.WorkspaceUseCase useCase;

    public SC02_CreateButtonDispatches(WorkspaceHarness harness, LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace.UseCases.WorkspaceUseCase useCase)
    {
        this.harness = harness;
        this.useCase = useCase;
        useCase.RunOnce(Given, When);
    }

    [Given("the templates page is rendered")]
    private void Given() => useCase.Cases["Page"] = harness.RenderTemplatesPage();

    [When("the new template control is clicked")]
    private void When()
    {
        var page = (Bunit.IRenderedComponent<TemplatesPage>)useCase.Cases["Page"]!;
        useCase.Cases["FormBefore"] = page.FindAll("[data-slot='create-form']").Count;

        page.FindAll("button").First(button => button.TextContent.Contains("New template", StringComparison.Ordinal)).Click();

        useCase.Cases["CreateContext"] = harness.Store.State.IsCreatingTemplate;
        useCase.Cases["FormAfter"] = page.FindAll("[data-slot='create-form']").Count;
    }

    [Then("the creating flag should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheClickDispatches() => useCase.Cases["CreateContext"].Should().Be(true);

    [Then("the form should be present")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheFormRenders() => ((int)useCase.Cases["FormAfter"]!).Should().Be(1);
}
#endif
