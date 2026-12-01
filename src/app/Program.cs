
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// The component library localizes its own chrome, so a host must register the
// localizer services before rendering its components.
builder.Services.AddLocalization();

// The page reads through the server, never through a bare HttpClient, so the
// base address is configuration and a missing value fails here rather than at
// the first render.
var apiBaseAddress = builder.Configuration["Tinytools:ApiBaseUrl"];
if (string.IsNullOrWhiteSpace(apiBaseAddress))
{
    throw new InvalidOperationException(
        "Set Tinytools:ApiBaseUrl (for example http://localhost:5199) so the app can reach the template API.");
}

builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(apiBaseAddress, UriKind.Absolute) });
builder.Services.AddScoped<ITemplateLibrary, HttpTemplateLibrary>();
builder.Services.AddScoped<TemplateEffects>();
builder.Services.AddScoped<TemplateSessionStore>();
// The workitems-style workspace keeps its own store and effects: one store per surface, so
// the two pages cannot fight over shared state.
builder.Services.AddScoped<LowlandTech.TinyTools.Frontend.Features.Templates.Workspace.TemplatesWorkspaceStore>();
builder.Services.AddScoped<LowlandTech.TinyTools.Frontend.Features.Templates.Workspace.TemplatesWorkspaceStore.Effects>();
// Workflow authoring has its own store and data path: one store per surface, so the two cannot fight over state.
builder.Services.AddScoped<IWorkflowLibrary, HttpWorkflowLibrary>();
builder.Services.AddScoped<LowlandTech.TinyTools.Frontend.Features.Workflows.WorkflowStore>();
builder.Services.AddScoped<LowlandTech.TinyTools.Frontend.Features.Workflows.WorkflowStore.Effects>();
// The package page resolves the seam; the host maps it onto its own store so both names share one instance.
builder.Services.AddScoped<LowlandTech.TinyTools.Frontend.Features.Templates.ITemplateStore>(services => services.GetRequiredService<TemplateSessionStore>());

var app = builder.Build();

// MapStaticAssets, not UseStaticFiles: it is what .NET 10 uses to serve the framework's own
// assets with their fingerprints, and it is what the shared shell uses. Without it the Blazor
// script and its framework files are not served the way the interactive runtime expects, so the
// page renders but never hydrates and every click is a no-op in the browser.
app.MapStaticAssets();
app.UseAntiforgery();

// MapRazorComponents discovers @page components in App's own assembly, and this host has none:
// every page lives in the frontend package, which Router already searches. Without the additional
// assembly the host listened, served static assets and answered every route with a bare 404 and a
// zero-length body - the pages existed but were never registered as endpoints.
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(TemplatesWorkspace).Assembly);

await app.RunAsync();

/// <summary>
/// A marker for the test host: <c>WebApplicationFactory&lt;T&gt;</c> binds to a type in the
/// entry assembly, and a top-level <c>Program</c> is internal. Naming the marker keeps the host
/// discoverable without making the generated Program public.
/// </summary>
public sealed class TinyToolsAppMarker;
