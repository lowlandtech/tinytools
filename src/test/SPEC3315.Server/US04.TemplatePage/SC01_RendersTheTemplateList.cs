#if NET10_0_OR_GREATER
extern alias app;

using Bunit;
using LowlandTech.TinyTools.Core.Abstractions;
using LowlandTech.TinyTools.Frontend.Features.Templates;
using Microsoft.Extensions.DependencyInjection;
using TemplateSessionStore = LowlandTech.TinyTools.Frontend.Features.Templates.TemplateSessionStore;
using TemplatesPage = LowlandTech.TinyTools.Frontend.Features.Templates.TemplatesPage;

namespace LowlandTech.TinyTools.Tests.SPEC3315.Server.US04.TemplatePage;

[Trait(Spec.SPEC, "3315")]
[Trait(Spec.SC, "01")]
[UserStory("04", "The app hosts the templates page on LowlandTech.Components")]
public sealed class SC01_RendersTheTemplateList : IDisposable, IClassFixture<UseCases.TemplatePageUseCase>
{
    private readonly UseCases.TemplatePageUseCase useCase;
    private readonly BunitContext _context = new();

    public SC01_RendersTheTemplateList(UseCases.TemplatePageUseCase useCase)
    {
        this.useCase = useCase;
        useCase.RunOnce(Given, When);
    }

    [Given("a library holding two templates")]
    private void Given()
    {
        _context.Services.AddLocalization();
        _context.Services.AddScoped<ITemplateLibrary>(_ => new TemplateLibraryStub(TemplatePageFixture.TwoTemplates()));
        _context.Services.AddScoped<TemplateEffects>();
        _context.Services.AddScoped<TemplateSessionStore>();
        _context.Services.AddScoped<ITemplateStore>(services => services.GetRequiredService<TemplateSessionStore>());

        // Seeding the store before the render is what removes the wait: the page's first render
        // already sees the data, so an assertion follows the render directly. A WaitForState here
        // was compensating for an async load the test never needed to exercise.
        var store = _context.Services.BuildServiceProvider().GetRequiredService<ITemplateStore>();
        var templates = TemplatePageFixture.TwoTemplates();
        store.Dispatch(new TemplatesLoaded([.. templates], []));
    }

    [When("the templates page renders")]
    private void When()
    {
        var page = _context.Render<TemplatesPage>();
        useCase.Cases["Markup"] = page.Markup;
    }

    [Then("the markup should contain EntityClass")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_LoadedTemplatesAreVisible() => ((string)useCase.Cases["Markup"]!).Should().Contain("EntityClass");

    public void Dispose() => _context.Dispose();
}
#endif
