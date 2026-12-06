#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3300.TemplateEngine.US15.LiteralAtSign;

using LowlandTech.TinyTools.Tests.SPEC3300.TemplateEngine.US15.LiteralAtSign.UseCases;

/// <summary>
/// A template can emit one literal <c>@</c>, so a generator can produce Razor, CSHTML or PowerShell.
///
/// Measured before implementation: <c>a&#64;@b</c> emitted two characters, <c>a\@b</c> emitted two, and a bare
/// <c>@foreach</c> was executed rather than written — while <c>@page</c> and <c>@code</c> passed through untouched.
/// An author could not tell which <c>@</c> was safe, and a 9 KB Razor page came out as 932 bytes because the engine
/// consumed the first <c>@foreach</c> in it.
/// </summary>
[Trait(Spec.SPEC, "3300")]
[Trait(Spec.SC, "15")]
[UserStory("15", "A literal at sign can be emitted")]
public sealed class SC01_EmitsLiteralAtSign : IClassFixture<LiteralAtSignUseCase>
{
    private readonly LiteralAtSignUseCase useCase;

    public SC01_EmitsLiteralAtSign(LiteralAtSignUseCase useCase) => this.useCase = useCase;

    [Given("templates containing each escaping form")]
    [When("each is rendered")]
    [Then("each observation should be recorded")]
    private void Given() => useCase.Results["Given"] = true;

    [Then("the escaped at sign should be exact")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_AnEscapeEmitsOneAtSign() => useCase.Results["Escaped"].Should().Be("a@b");

    [Then("the escape before a directive should be exact")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheEscapeWorksBeforeADirectiveKeyword() =>
        useCase.Results["BeforeDirective"].Should().Be("@foreach (var x in y) { }");

    [Then("the escape before an identifier should be exact")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TheEscapeWorksBeforeAnIdentifier() => useCase.Results["BeforeIdentifier"].Should().Be("@page \"/x\"");

    [Then("the unescaped directive still renders flags should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_UnescapedDirectivesKeepTheirBehaviour() => useCase.Results["DirectiveUnchanged"].Should().Be(true);

    [Then("the razor sample renders flags should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_ARazorFileCanBeGenerated() => useCase.Results["RazorSample"].Should().Be(true);
}

#endif
