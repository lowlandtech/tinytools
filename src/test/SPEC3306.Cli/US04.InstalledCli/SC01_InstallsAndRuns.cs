#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3306.Cli.US04.InstalledCli;

using LowlandTech.TinyTools.Tests.SPEC3306.Cli.US04.InstalledCli.UseCases;

/// <summary>
/// The CLI installs as a tool and runs with no source checkout present.
///
/// The defect this closes was observed in use: a consumer rendered by running `dotnet run --project …/src/cli`, so
/// every render was a build of a tree it did not own, and one run failed with "The build failed" while another lane
/// was editing that source. The identical rerun passed. The failure was indistinguishable from a template defect.
///
/// A packed tool installed to its own directory, exercised with its working directory outside the repository, is
/// what makes "no checkout" a fact rather than an assumption.
/// </summary>
[Trait(Spec.SPEC, "3306")]
[Trait(Spec.SC, "04")]
[UserStory("04", "The CLI is installable and runs without a source checkout")]
public sealed class SC01_InstallsAndRuns : IClassFixture<InstalledCliUseCase>
{
    private readonly InstalledCliUseCase useCase;

    public SC01_InstallsAndRuns(InstalledCliUseCase useCase) => this.useCase = useCase;

    [Given("the CLI packed as a dotnet tool and installed outside the repository")]
    [When("it renders a template from a file and from stdin, and reports its version")]
    [Then("each observation should be recorded")]
    private void Given() => useCase.Results["Given"] = true;

    [Then("the install succeeded flag should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheCliInstallsAsATool() => useCase.Results["Installed"].Should().Be(true);

    [Then("the version was reported flag should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_TheToolReportsItsVersion() => useCase.Results["VersionReported"].Should().Be(true);

    [Then("the file render output should be exact")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_ItRendersFromAFile() => useCase.Results["FileOutput"].Should().Be("Hello Ada");

    [Then("the stdin render output should be exact")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_ItRendersFromStdin() => useCase.Results["StdinOutput"].Should().Be("Piped Ada");

    [Then("the no checkout flag should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_ItRunsWithNoCheckoutPresent() => useCase.Results["NoCheckout"].Should().Be(true);

    [Then("the tree independence flag should be true")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_ABrokenSourceTreeCannotAffectIt() => useCase.Results["TreeIndependent"].Should().Be(true);
}

#endif
