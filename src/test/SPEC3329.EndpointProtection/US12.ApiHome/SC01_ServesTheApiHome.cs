#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US12.ApiHome;

/// <summary>
/// The standalone host answers its own root with a browsable API page, served from the same
/// document the approved contract already governs (SPEC3346).
///
/// Two things this proves rather than assumes: the page is reachable at "/" rather than at a
/// sub-path a reader would have to know, and the document it renders matches the approved template paths.
/// </summary>
[Trait(Spec.SPEC, "3346")]
[Trait(Spec.SC, "01")]
[UserStory("01", "The API root shows the documented surface")]
public sealed class SC01_ServesTheApiHome : IClassFixture<ApiHomeUseCase>
{
    private readonly ApiHomeUseCase useCase;

    public SC01_ServesTheApiHome(ApiHomeUseCase useCase)
    {
        this.useCase = useCase;
        useCase.RunOnce(Given, When);
    }

    [Given("the API host in development")]
    private void Given() =>
        useCase.Cases["Host"] = new TemplateApiFactory();

    [When("the root and its document are requested")]
    private void When()
    {
        using var host = (TemplateApiFactory)useCase.Cases["Host"]!;
        var client = host.CreateClient();

        var root = client.GetAsync("/").GetAwaiter().GetResult();
        useCase.Cases["RootStatus"] = (int)root.StatusCode;
        var rootBody = root.Content.ReadAsStringAsync().GetAwaiter().GetResult();

        var document = client.GetAsync("/openapi/v1.json").GetAwaiter().GetResult();
        useCase.Cases["DocumentStatus"] = (int)document.StatusCode;
        var documentBody = document.Content.ReadAsStringAsync().GetAwaiter().GetResult();

        using var parsed = JsonDocument.Parse(documentBody);
        using var approved = OpenApiContract.ReadApproved();
        useCase.Cases["PathsMatchContract"] = OpenApiContract.Paths(parsed.RootElement).SequenceEqual(OpenApiContract.Paths(approved.RootElement), StringComparer.Ordinal);
        useCase.Cases["OpenApi"] = parsed.RootElement.GetProperty("openapi").GetString();
        useCase.Cases["RootIsHtml"] = rootBody.Contains("<!doctype html", StringComparison.OrdinalIgnoreCase);
        useCase.Cases["RootMentionsScalar"] = rootBody.Contains("scalar", StringComparison.OrdinalIgnoreCase);
    }

    [Then("the root status should be 200")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_RootIsReachable() => ((int)useCase.Cases["RootStatus"]!).Should().Be(200);

    [Then("the root is html should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_RootIsADocument() => ((bool)useCase.Cases["RootIsHtml"]!).Should().BeTrue();

    [Then("the root mentions scalar should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_RootIsTheScalarPage() => ((bool)useCase.Cases["RootMentionsScalar"]!).Should().BeTrue();

    [Then("the document status should be 200")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_DocumentIsServed() => ((int)useCase.Cases["DocumentStatus"]!).Should().Be(200);

    [Then("the paths match the contract should be true")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_DocumentMatchesTheApprovedContract() => ((bool)useCase.Cases["PathsMatchContract"]!).Should().BeTrue();

    [Then("the openapi should be 3.1.1")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_DocumentKeepsItsVersion() => ((string)useCase.Cases["OpenApi"]!).Should().Be("3.1.1");
}
#endif
