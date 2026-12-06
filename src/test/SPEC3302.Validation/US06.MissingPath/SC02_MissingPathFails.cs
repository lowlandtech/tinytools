#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3302.Validation.US06.MissingPath;

using LowlandTech.TinyTools.Tests.SPEC3302.Validation.US06.MissingPath.UseCases;

/// <summary>
/// An interpolation path that does not resolve fails the render, and names the path.
///
/// The defect was filed with its own evidence: a template wrote
/// `namespace ${Context.Model.Inputs.apiNamespace}.Specs;` while its pinned data had no `Inputs`, and the generated
/// file contained `namespace .Specs;` — syntactically valid output with a hole in it, reported as success.
///
/// The distinction the facts pin is between a path that does not exist (a refusal) and a path that exists and is
/// empty (a successful substitution). Without both, "refuse on unresolved" would also refuse legitimate empty data.
/// </summary>
[Trait(Spec.SPEC, "3302")]
[Trait(Spec.SC, "06")]
[UserStory("06", "No silent empty output")]
public sealed class SC02_MissingPathFails : IClassFixture<MissingPathUseCase>
{
    private readonly MissingPathUseCase useCase;

    public SC02_MissingPathFails(MissingPathUseCase useCase) => this.useCase = useCase;

    [Given("a model without the named path, and a model with it set to empty")]
    [When("a template that interpolates it is rendered")]
    [Then("each observation should be recorded")]
    private void Given() => useCase.Results["Given"] = true;

    [Then("the missing path failed flag should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_AMissingPathFailsTheRender() => useCase.Results["MissingFailed"].Should().Be(true);

    [Then("the missing path named flag should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheDiagnosticNamesThePath() => useCase.Results["NamedPath"].Should().Be(true);

    [Then("the empty value output should be exact")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_AnEmptyValueStillSubstitutes() => useCase.Results["EmptyOutput"].Should().Be("before [] after");

    [Then("the lenient opt out flag should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_AnOptOutRendersAsNothing() => useCase.Results["LenientSubstituted"].Should().Be(true);

    [Then("the no file written flag should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_AFailedRenderWritesNothing() => useCase.Results["NoFileWritten"].Should().Be(true);
}

#endif
