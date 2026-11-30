#if NET10_0_OR_GREATER
using Bunit;
using LowlandTech.TinyTools.Core.Abstractions;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace;
using LowlandTech.TinyTools.Core.Entities;
using LowlandTech.TinyTools.Frontend.Features.Templates;
using Microsoft.Extensions.DependencyInjection;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace.UseCases;

/// <summary>
/// The harness for the template workspace: it owns the store, the library double and a bUnit
/// context, so a test dispatches and reads markup in one step with nothing to wait for.
///
/// The determinism rule is why this type exposes no waiting helper. A bound slot and an action
/// dispatch either pass or fail; if a test needs <c>WaitForState</c>, a timer or a sleep, the
/// binding is missing. Its absence here is deliberate.
/// </summary>
public sealed class WorkspaceHarness : IDisposable
{
    private readonly BunitContext context = new();

    public WorkspaceHarness()
    {
        Library = new StubLibrary(WorkspaceFixture.WithOneVersion());
        Store = new TemplateSessionStore();

        // The TreeView persists expansion to localStorage. A deterministic harness answers the
        // call rather than letting bUnit fail it, so no scenario depends on the browser.
        context.JSInterop.Mode = JSRuntimeMode.Loose;

        context.Services.AddLocalization();
        context.Services.AddSingleton<ITemplateLibrary>(Library);
        context.Services.AddSingleton<ITemplateStore>(Store);
        context.Services.AddSingleton(new TemplateEffects(Library));

        // The page under test is the workitems-style workspace, which owns its own store and
        // effects. Registering them here keeps the harness aligned with the page that exists rather
        // than the one it replaced.
        context.Services.AddSingleton(WorkspaceStore);
        context.Services.AddSingleton(new LowlandTech.TinyTools.Frontend.Features.Templates.Workspace.TemplatesWorkspaceStore.Effects(Library));
    }

    /// <summary>The workspace store, shared with the rendered page.</summary>
    public LowlandTech.TinyTools.Frontend.Features.Templates.Workspace.TemplatesWorkspaceStore WorkspaceStore { get; } = new();

    public ITemplateStore Store { get; }

    public StubLibrary Library { get; }

    /// <summary>
    /// Renders the workspace with the store already holding its data, so the first render is
    /// complete on return and a test can assert immediately.
    /// </summary>
    public IRenderedComponent<TemplatesWorkspace> RenderTemplatesWorkspace()
    {
        Seed();
        return context.Render<TemplatesWorkspace>();
    }

    /// <summary>Renders the workspace editor with a selected version.</summary>
    public IRenderedComponent<TemplatesWorkspace> RenderWorkspace()
    {
        Seed();
        return context.Render<TemplatesWorkspace>();
    }

    private void Seed()
    {
        if (Store.State.AllItems.Count > 0) return;

        // Load synchronously through the recording library, so there is no in-flight task when
        // the component renders. The store is the component's input, not its responsibility.
        var templates = Library.ListAsync().GetAwaiter().GetResult();
        Store.Dispatch(new TemplatesLoaded(templates, []));
    }

    /// <summary>Dispatches an action and returns the state the reducer produced for it.</summary>
    public TemplateState Dispatch(object action)
    {
        Store.Dispatch(action);
        return Store.State;
    }

    public void Dispose() => context.Dispose();

    /// <summary>
    /// A recording library whose every call completes synchronously, which is what lets a test
    /// assert immediately after a dispatch: there is no in-flight task to await.
    /// </summary>
    public sealed class StubLibrary(params Template[] templates) : ITemplateLibrary
    {
        private readonly List<Template> items = [.. templates];

        public int UpdateCalls { get; private set; }

        public int ValidateCalls { get; private set; }

        public TemplateValidation ValidationToReturn { get; set; } = new(true, "rendered", "rendered");

        public Task<List<Template>> ListAsync(CancellationToken ct = default) =>
            Task.FromResult<List<Template>>([.. items]);

        public Task<Template?> GetAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(items.FirstOrDefault(t => t.Id == id));

        public Task<Template> CreateAsync(Template template, CancellationToken ct = default)
        {
            items.Add(template);
            return Task.FromResult(template);
        }

        public Task<Template?> UpdateAsync(Template template, CancellationToken ct = default)
        {
            UpdateCalls++;
            var index = items.FindIndex(t => t.Id == template.Id);
            if (index >= 0) items[index] = template;
            return Task.FromResult<Template?>(template);
        }

        public Task<TemplateVersion?> CreateVersionAsync(Guid templateId, TemplateVersionDraft draft, CancellationToken ct = default) =>
            Task.FromResult<TemplateVersion?>(null);

        public Task<bool> SetVersionDefaultAsync(Guid templateId, Guid versionId, TemplateVersionDefaultChange change, CancellationToken ct = default) =>
            Task.FromResult(false);

        public Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(items.RemoveAll(t => t.Id == id) > 0);

        public Task<string> RenderAsync(string template, string json, CancellationToken ct = default) =>
            Task.FromResult(template);
        public Task<TemplateValidation> ValidateVersionAsync(Guid versionId, CancellationToken ct = default)
        {
            ValidateCalls++;
            return Task.FromResult(ValidationToReturn);
        }
    }
}
#endif
