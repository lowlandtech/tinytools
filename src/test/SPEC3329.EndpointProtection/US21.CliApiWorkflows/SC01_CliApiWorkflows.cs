#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US21.CliApiWorkflows.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US21.CliApiWorkflows;

/// <summary>
/// The CLI runs a workflow whose definition came from the API.
///
/// The mode is a second source for the same definition, not a second runner: the same runner executes it, the same
/// command policy refuses it, and the same path confinement applies. These facts observe the process an agent would
/// actually start.
/// </summary>
[Trait(Spec.SPEC, "3363")]
[Trait(Spec.SC, "01")]
[UserStory("01", "An agent runs an API-backed workflow version locally")]
public sealed class SC01_CliApiWorkflows : IClassFixture<CliApiUseCase>
{
    private readonly CliApiUseCase useCase;

    public SC01_CliApiWorkflows(CliApiUseCase useCase) => this.useCase = useCase;

    [Given("a workflow stored in a running API and a local root")]
    [When("the CLI runs it in API mode")]
    [Then("each observation should be recorded")]
    private void Given() => useCase.Cases["Given"] = true;

    [Then("the pinned exit should be 0")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_AnExplicitVersionRuns() => useCase.Case<int>("PinnedExit").Should().Be(0);

    [Then("the pinned reports version should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheResolvedVersionIsPrinted() => useCase.Case<bool>("PinnedReportsVersion").Should().Be(true);

    [Then("the pinned wrote output should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_TheOutputIsWrittenLocally() => useCase.Case<bool>("PinnedWroteOutput").Should().Be(true);

    [Then("the resolved exit should be 0")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_TheServerDefaultIsResolved() => useCase.Case<int>("ResolvedExit").Should().Be(0);

    [Then("the resolved reports version should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_TheDefaultIsReportedBeforeExecuting() => useCase.Case<bool>("ResolvedReportsVersion").Should().Be(true);

    [Then("the refused exit should be rejected")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_ARefusedCommandExitsNonZero() => useCase.Case<bool>("RefusedFailed").Should().Be(true);

    [Then("the refused message should be true")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_TheRefusalSaysWhy() => useCase.Case<bool>("RefusedMessage").Should().Be(true);

    [Then("the credential not in argv should be true")]
    [Trait("UAC", "08"), Fact]
    public void UAC08_TheCredentialStaysOutOfArgv() => useCase.Case<bool>("CredentialNotInArgv").Should().Be(true);

    [Then("the missing exit should be rejected")]
    [Trait("UAC", "09"), Fact]
    public void UAC09_AnUnknownWorkflowIsRefused() => useCase.Case<bool>("MissingFailed").Should().Be(true);

    [Then("the file mode exit should be 0")]
    [Trait("UAC", "10"), Fact]
    public void UAC10_FileModeStillWorks() => useCase.Case<int>("FileModeExit").Should().Be(0);

    [Then("the file mode wrote output should be true")]
    [Trait("UAC", "11"), Fact]
    public void UAC11_FileModeStillWritesOutput() => useCase.Case<bool>("FileModeWroteOutput").Should().Be(true);
}
#endif