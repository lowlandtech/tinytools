namespace LowlandTech.TinyTools.Tests.SPEC3327.MsBuild.US01.Targets;

/// <summary>
/// Rendering into a consumer project still works, as a build step the consumer runs rather than an
/// MSBuild target injected by the package (SPEC3349). Same outcomes - written, exact, repeatable,
/// broken input refused - via the packaged <c>tinytools render --strict</c> command.
/// </summary>
[Trait(Spec.SPEC, "3327")]
[Trait(Spec.SC, "01")]
[UserStory("01", "Templates render into a consumer project from a committed build step")]
public sealed class SC01_RendersDuringBuild : IClassFixture<UseCases.MsBuildUseCase>
{
    private readonly UseCases.MsBuildUseCase useCase;
    private string consumer = string.Empty;
    private string tools = string.Empty;

    public SC01_RendersDuringBuild(UseCases.MsBuildUseCase useCase)
    {
        this.useCase = useCase;
        useCase.RunOnce(Given, When);
    }

    [Given("a consumer project with a template and a model, and the published engine")]
    private void Given()
    {
        var workspace = Path.Combine(Path.GetTempPath(), "tinytools-render-" + Guid.NewGuid().ToString("N"));
        consumer = Path.Combine(workspace, "Consumer");
        tools = Path.Combine(workspace, "tools");
        Directory.CreateDirectory(consumer);
        Directory.CreateDirectory(tools);

        var root = UseCases.MsBuildUseCase.RepositoryRoot();
        // Publish the CLI the way a consumer installs it: a tool they run on purpose, not a target.
        useCase.Cases["Publish"] = UseCases.MsBuildUseCase.Run(
            "dotnet",
            ["publish", Path.Combine(root, "src", "cli", "LowlandTech.TinyTools.Cli.csproj"), "-c", "Release", "-o", tools],
            root).Exit;

        File.WriteAllText(Path.Combine(consumer, "greeting.tmpl"), "Hello ${Context.Model.Name}");
        File.WriteAllText(Path.Combine(consumer, "model.json"), "{\"Name\":\"Ada\"}");
    }

    [When("the build step renders the template twice and then a broken one")]
    private void When()
    {
        var output = Path.Combine(consumer, "generated", "greeting.txt");
        useCase.Cases["First"] = Run("greeting.tmpl", output);
        useCase.Cases["Exists"] = File.Exists(output);
        useCase.Cases["Text"] = File.Exists(output) ? File.ReadAllText(output) : "missing";

        Thread.Sleep(1100);
        useCase.Cases["Second"] = Run("greeting.tmpl", output);
        useCase.Cases["Stable"] = File.Exists(output) && File.ReadAllText(output) == (string)useCase.Cases["Text"]!;

        File.WriteAllText(Path.Combine(consumer, "greeting.tmpl"), "Hello ${Context.Model.Typo}");
        useCase.Cases["Broken"] = Run("greeting.tmpl", output);
    }

    private (int Exit, string Output) Run(string template, string output) =>
        UseCases.MsBuildUseCase.Run(
            Path.Combine(tools, "tinytools.exe"),
            ["render", Path.Combine(consumer, template), "--model", Path.Combine(consumer, "model.json"),
             "--output", output, "--root", consumer, "--strict"],
            consumer);

    private int Exit(string key) => ((ValueTuple<int, string>)useCase.Cases[key]!).Item1;
    private string Out(string key) => ((ValueTuple<int, string>)useCase.Cases[key]!).Item2;

    [Then("the publish exit should be 0")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_EnginePublishes() => ((int)useCase.Cases["Publish"]!).Should().Be(0);

    [Then("the first exit should be 0")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_FirstRenderSucceeds() => Exit("First").Should().Be(0);

    [Then("the output existence should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_WritesTheOutput() => ((bool)useCase.Cases["Exists"]!).Should().BeTrue();

    [Then("the output text should be exact")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_RendersTheTemplate() => ((string)useCase.Cases["Text"]!).Should().Be("Hello Ada");

    [Then("the second exit should be 0")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_SecondRenderSucceeds() => Exit("Second").Should().Be(0);

    [Then("the stable flag should be true")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_IsIdempotent() => ((bool)useCase.Cases["Stable"]!).Should().BeTrue();

    [Then("the broken exit should be refused")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_FailsOnABrokenTemplate() => Exit("Broken").Should().NotBe(0);

    [Then("the broken output should contain the refusal")]
    [Trait("UAC", "08"), Fact]
    public void UAC07b_ReportsTheDiagnostic() => Out("Broken").Should().Contain("failed");
}
