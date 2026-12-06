#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3300.TemplateEngine.US14.LoopExpressions;

using LowlandTech.TinyTools.Tests.SPEC3300.TemplateEngine.US14.LoopExpressions.UseCases;

/// <summary>
/// A loop collection may be an expression, not only a path.
///
/// Measured before implementation: <c>@foreach (var c in Context.Model.columns.Where(c =&gt; c.name != "Id"))</c>
/// was emitted into the output verbatim and the render reported success, so the consumer received a file
/// containing template source instead of data.
///
/// The supported expressions are the ones a template actually writes, expressed in the engine's own terms: a
/// <c>Where</c> predicate and an <c>OrderBy</c> member. They are translated to the pipe helpers that already
/// implement filtering and ordering, so there is one implementation of each rule rather than two.
/// </summary>
[Trait(Spec.SPEC, "3300")]
[Trait(Spec.SC, "14")]
[UserStory("14", "A loop collection accepts a filter or an order expression")]
public sealed class SC01_AcceptsLoopExpressions : IClassFixture<LoopExpressionUseCase>
{
    private readonly LoopExpressionUseCase useCase;

    public SC01_AcceptsLoopExpressions(LoopExpressionUseCase useCase) => this.useCase = useCase;

    [Given("a model with an unordered collection")]
    [When("templates filter and order it in the loop directive")]
    [Then("each observation should be recorded")]
    private void Given() => useCase.Results["Given"] = true;

    [Then("the where render should be exact")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_AWherePredicateFiltersTheIteration() => useCase.Results["WhereOutput"].Should().Be("Email;\nName;");

    [Then("the orderby render should be exact")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_AnOrderByOrdersTheIteration() => useCase.Results["OrderByOutput"].Should().Be("Ada;\nBob;\nZoe;");

    [Then("the null expression failed flag should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_ANullExpressionRefusesWithADiagnostic() => useCase.Results["NullFailed"].Should().Be(true);

    [Then("the invalid expression failed flag should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_AnInvalidExpressionNamesTheLine() => useCase.Results["InvalidNamedLine"].Should().Be(true);

    [Then("the verbatim directive flag should be false")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_NoDirectiveTextReachesTheOutput() => useCase.Results["VerbatimLeaked"].Should().Be(false);
}

#endif
