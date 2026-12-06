#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3302.Validation.US05.RenderFailure;

using LowlandTech.TinyTools.Tests.SPEC3302.Validation.US05.RenderFailure.UseCases;

/// <summary>
/// A render either produces the whole output or refuses with a diagnostic naming the directive.
///
/// The defect this closes was measured, not imagined: a template whose <c>@@foreach</c> collection could not be
/// resolved rendered <c>START\nEND</c>, wrote the file, exited 0 and reported success. The 9 KB to 932-byte
/// truncation in the evidence is the same failure seen from the consumer's side.
///
/// Each fact observes one thing a caller needs: the refusal, its text, that no file was written, and that a
/// successful render is unchanged.
/// </summary>
[Trait(Spec.SPEC, "3302")]
[Trait(Spec.SC, "05")]
[UserStory("05", "A render fails loudly instead of writing a truncated file")]
public sealed class SC01_FailsInsteadOfTruncating : IClassFixture<RenderFailureUseCase>
{
    private readonly RenderFailureUseCase useCase;

    public SC01_FailsInsteadOfTruncating(RenderFailureUseCase useCase) => this.useCase = useCase;

    [Given("a template whose foreach collection cannot be resolved")]
    [When("the template is rendered to an output path")]
    [Then("each observation should be recorded")]
    private void Given() => useCase.Results["Given"] = true;

    [Then("the unresolved render failed flag should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_AnUnresolvedDirectiveFails() => useCase.Results["UnresolvedFailed"].Should().Be(true);

    [Then("the unclosed render failed flag should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_AnUnclosedBlockFails() => useCase.Results["UnclosedFailed"].Should().Be(true);

    [Then("the diagnostic names the directive flag should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TheDiagnosticNamesTheDirective() => useCase.Results["DiagnosticNamed"].Should().Be(true);

    [Then("the diagnostic has a line flag should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_TheDiagnosticCarriesALine() => useCase.Results["DiagnosticHasLine"].Should().Be(true);

    [Then("the failure wrote no file flag should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_AFailedRenderWritesNothing() => useCase.Results["NoFileWritten"].Should().Be(true);

    [Then("the success is unchanged flag should be true")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_ASuccessfulRenderIsUnchanged() => useCase.Results["SuccessUnchanged"].Should().Be(true);
}

#endif
