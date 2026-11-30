#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Frontend.Features.Templates;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace;

/// <summary>
/// The workspace's Save predicate is the single authority on whether a version may be stored,
/// and it is derived from the content actually in the editor rather than from the last verdict
/// that happened to be returned.
///
/// No scenario waits. A dispatch is applied synchronously by the reducer, so the state asserted
/// directly afterwards proves the binding exists - and would fail if it were removed. That is the
/// point: a test that only passes because it waited cannot tell you the binding is gone.
/// </summary>
[Trait(Spec.SPEC, "3351")]
[Trait(Spec.SC, "01")]
[UserStory("01", "A template version is edited as data and text and validates itself before saving")]
public sealed class SC01_ValidatesBeforeSaving : IClassFixture<WorkspaceHarness>, IClassFixture<WorkspaceUseCase>
{
    private readonly WorkspaceHarness harness;
    private readonly WorkspaceUseCase useCase;

    public SC01_ValidatesBeforeSaving(WorkspaceHarness harness, WorkspaceUseCase useCase)
    {
        this.harness = harness;
        this.useCase = useCase;
        useCase.RunOnce(Given, When);
    }

    [Given("a workspace holding one version whose content is unvalidated")]
    private void Given() => useCase.Cases["Initial"] = harness.Store.State;

    [When("the version is validated and then edited")]
    private void When()
    {
        useCase.Cases["Validated"] = harness.Dispatch(new TemplateValidateCompleted(new(true, "rendered", "rendered"), null));
        useCase.Cases["Edited"] = harness.Dispatch(new TemplateEditorChanged("content", "class ${Name} // edited"));
        useCase.Cases["Revalidated"] = harness.Dispatch(new TemplateValidateCompleted(new(true, "rendered", "rendered"), null));
        useCase.Cases["Refused"] = harness.Dispatch(new TemplateValidateCompleted(new(false, "class Typo", "class Order"), null));
        useCase.Cases["Markup"] = harness.RenderWorkspace().Markup;
    }

    [Then("the initial can save should be false")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_UnvalidatedContentCannotBeSaved() => ((TemplateState)useCase.Cases["Initial"]!).CanSave.Should().BeFalse();

    [Then("the validated can save should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_ValidatedContentCanBeSaved() => ((TemplateState)useCase.Cases["Validated"]!).CanSave.Should().BeTrue();

    [Then("the edited can save should be false")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_EditingAfterValidationDisablesSave() => ((TemplateState)useCase.Cases["Edited"]!).CanSave.Should().BeFalse();

    [Then("the revalidated can save should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_RevalidatingRestoresSave() => ((TemplateState)useCase.Cases["Revalidated"]!).CanSave.Should().BeTrue();

    [Then("the refused can save should be false")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_ARefusedVerdictLeavesSaveClosed() => ((TemplateState)useCase.Cases["Refused"]!).CanSave.Should().BeFalse();

    [Then("the workspace markup should contain the template")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_TheTreeShowsTheTemplate() => ((string)useCase.Cases["Markup"]!).Should().Contain("EntityClass");
}
#endif
