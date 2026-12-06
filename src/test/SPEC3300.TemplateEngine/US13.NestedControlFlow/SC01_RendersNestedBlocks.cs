#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3300.TemplateEngine.US13.NestedControlFlow;

using LowlandTech.TinyTools.Tests.SPEC3300.TemplateEngine.US13.NestedControlFlow.UseCases;

/// <summary>
/// Directives nested inside a directive block render, including when the template has no real line breaks.
///
/// Nesting itself already worked and is kept here so it cannot regress. What failed was the shape the evidence came
/// from: the template store returns a body as JSON, so its breaks arrive as the two characters `\` and `n`, and the
/// block scanner — which splits on real newlines — found no line beginning with `@foreach`. The whole template then
/// rendered to nothing, which is the 9 KB to 932-byte truncation seen from the consumer's side.
/// </summary>
[Trait(Spec.SPEC, "3300")]
[Trait(Spec.SC, "13")]
[UserStory("13", "Nested template control flow")]
public sealed class SC01_RendersNestedBlocks : IClassFixture<NestedControlFlowUseCase>
{
    private readonly NestedControlFlowUseCase useCase;

    public SC01_RendersNestedBlocks(NestedControlFlowUseCase useCase) => this.useCase = useCase;

    [Given("a model with a collection of items each carrying a collection")]
    [When("templates nest loops and conditions, with and without real line breaks")]
    [Then("each observation should be recorded")]
    private void Given() => useCase.Results["Given"] = true;

    [Then("the nested inner collection flag should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_AnInnerLoopIteratesItsOwnCollection() => useCase.Results["InnerIterated"].Should().Be(true);

    [Then("the nested emits no directive flag should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_NoDirectiveTextReachesTheOutput() => useCase.Results["NoDirectiveText"].Should().Be(true);

    [Then("the if inside foreach flag should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_AnIfInsideALoopFiltersPerItem() => useCase.Results["IfFiltered"].Should().Be(true);

    [Then("the three levels flag should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_ThreeLevelsDeepRenderClean() => useCase.Results["ThreeLevels"].Should().Be(true);

    [Then("the literal break template flag should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_LiteralBreakSequencesAreTreatedAsBreaks() => useCase.Results["LiteralBreaks"].Should().Be(true);
}

#endif
