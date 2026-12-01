#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace;

/// <summary>
/// Validity is a property of the bytes in the editor, not of the last verdict that happened to be
/// returned: the state records the fingerprint the server accepted, and any edit changes the
/// fingerprint, so a stale verdict cannot claim the current content was validated.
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

    [Then("the initial invalid content flag should be false")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_UnvalidatedContentIsNotValid() => WorkspaceHarness.StateOf(useCase.Cases, "Initial").IsCurrentContentValid.Should().BeFalse();

    [Then("the validated invalid content flag should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_ValidationRecordsTheAcceptedContent() => WorkspaceHarness.StateOf(useCase.Cases, "Validated").IsCurrentContentValid.Should().BeTrue();

    [Then("the edited invalid content flag should be false")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_EditingInvalidatesTheRecordedVerdict() => WorkspaceHarness.StateOf(useCase.Cases, "Edited").IsCurrentContentValid.Should().BeFalse();

    [Then("the revalidated invalid content flag should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_RevalidatingRecordsTheContentAgain() => WorkspaceHarness.StateOf(useCase.Cases, "Revalidated").IsCurrentContentValid.Should().BeTrue();

    [Then("the refused invalid content flag should be false")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_ARefusedVerdictIsNotRecordedAsValid() => WorkspaceHarness.StateOf(useCase.Cases, "Refused").IsCurrentContentValid.Should().BeFalse();

    [Then("the workspace markup should contain the template")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_TheTreeShowsTheTemplate() => ((string)useCase.Cases["Markup"]!).Should().Contain("EntityClass");
}
#endif
