#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3302.Validation.US06.SingleLineBlock;

using LowlandTech.TinyTools.Tests.SPEC3302.Validation.US06.SingleLineBlock.UseCases;

/// <summary>
/// A directive whose block opens and closes on one line renders its body.
///
/// Filed with its own evidence: `@foreach (var t in Context.Model.tables) {<t>${t.name}</t>}` produced a zero-byte
/// file reported as rendered, while the same loop across three lines worked. The scanner is line-oriented, so a block
/// that never occupies its own lines was not seen at all.
///
/// UAC02 is the fact that matters most: the two forms must be byte-identical, because otherwise an author still has
/// to know which formatting is significant.
/// </summary>
[Trait(Spec.SPEC, "3302")]
[Trait(Spec.SC, "06")]
[UserStory("06", "No silent empty output")]
public sealed class SC01_SingleLineBlockRenders : IClassFixture<SingleLineBlockUseCase>
{
    private readonly SingleLineBlockUseCase useCase;

    public SC01_SingleLineBlockRenders(SingleLineBlockUseCase useCase) => this.useCase = useCase;

    [Given("the same model and a template in one-line and multi-line form")]
    [When("both are rendered")]
    [Then("each observation should be recorded")]
    private void Given() => useCase.Results["Given"] = true;

    [Then("the one line output should be exact")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_AOneLineLoopRendersItsBody() => useCase.Results["OneLineOutput"].Should().Be("<t>Customer</t>\n<t>Order</t>");

    [Then("the forms agree flag should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_OneLineAndMultiLineAgree() => useCase.Results["FormsAgree"].Should().Be(true);

    [Then("the one line if output should be exact")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_AOneLineIfBehavesTheSame() => useCase.Results["OneLineIf"].Should().Be("yes");

    [Then("the unparsable failed flag should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_AnUnparsableOneLinerFails() => useCase.Results["UnparsableFailed"].Should().Be(true);

    [Then("the brace in string flag should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_ABraceInAStringIsNotADelimiter() => useCase.Results["BraceInString"].Should().Be(true);

    [Then("the nested flag should be true")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_NestedBlocksStillRender() => useCase.Results["Nested"].Should().Be(true);
}

#endif
