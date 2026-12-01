#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Core.Entities;
using LowlandTech.TinyTools.Frontend.Features.Templates;
using LowlandTech.TinyTools.Frontend.Features.Templates.Workspace;

namespace LowlandTech.TinyTools.Tests.SPEC3315.Server.US03.TemplateStore;

[Trait(Spec.SPEC, "3315")]
[Trait(Spec.SC, "04")]
[UserStory("03", "Arrow navigation reuses templates already loaded by the workspace")]
public sealed class SC04_ReusesLoadedTemplateRecords : IAsyncLifetime, IClassFixture<UseCases.TemplateStoreUseCase>
{
    private readonly UseCases.TemplateStoreUseCase useCase;

    public SC04_ReusesLoadedTemplateRecords(UseCases.TemplateStoreUseCase useCase) => this.useCase = useCase;

    [Given("the workspace and version store start without loaded templates")]
    private void Given() { }

    [When("workspace load is followed by selecting every template version")]
    private async Task WhenAsync()
    {
        var templates = Enumerable.Range(1, 3).Select(index => MakeTemplate($"Template {index}")).ToList();
        var library = new StubLibrary { Templates = templates };
        var workspace = new TemplatesWorkspaceStore();
        var versionStore = new RecordingStore();
        await new TemplatesWorkspaceStore.Effects(library).LoadAsync(workspace);
        var effects = new TemplateEffects(library);
        effects.LoadCached(versionStore, workspace.State.Templates);

        foreach (var template in templates)
        foreach (var version in template.Versions)
            await effects.SelectNodeAsync(versionStore,
                new TemplateSelectNode($"version:{version.Id}", version.Name, "version", version.Id));

        useCase.Cases["ListReads"] = library.Calls.Count(call => call == "list");
        useCase.Cases["DetailReads"] = library.Calls.Count(call => call == "get");
    }

    public ValueTask InitializeAsync()
    {
        useCase.RunOnce(Given, () => WhenAsync().GetAwaiter().GetResult());
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static Template MakeTemplate(string name)
    {
        var id = Guid.NewGuid();
        return new Template
        {
            Id = id,
            Name = name,
            Versions = [new TemplateVersion { Id = Guid.NewGuid(), TemplateId = id, Name = "v1" }],
        };
    }

    [Then("the list read count should be 1")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_UsesOneListRead() => ((int)useCase.Cases["ListReads"]!).Should().Be(1);

    [Then("the template detail read count should be 0")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_UsesLoadedDetails() => ((int)useCase.Cases["DetailReads"]!).Should().Be(0);
}
#endif
