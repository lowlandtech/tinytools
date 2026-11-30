#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;

/// <summary>Boots one box and records whether the API and the app each answer, and reach each other.</summary>
public sealed class BoxProbeUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();

        using var api = box.ApiClient();
        using var apiResponse = await api.GetAsync("/api/templates");
        Results["ApiStatus"] = (int)apiResponse.StatusCode;

        using var app = box.CreateAppClient();
        using var appResponse = await app.GetAsync("/templates");
        Results["AppStatus"] = (int)appResponse.StatusCode;

        var body = await appResponse.Content.ReadAsStringAsync();
        // The page shows its own refusal when the library is unreachable, so absence of that text
        // is the honest signal that the app reached the API.
        Results["AppReachedApi"] = !body.Contains("template library is unavailable", StringComparison.OrdinalIgnoreCase);
        Results["AppBody"] = body.Length > 400 ? body[..400] : body;

        // Does the box's Kestrel host actually serve the Blazor script? Without it the page
        // renders but never hydrates, so every click is a no-op in the browser.
        using var script = await app.GetAsync("/_framework/blazor.web.js");
        Results["ScriptStatus"] = (int)script.StatusCode;
        Results["ScriptLength"] = (await script.Content.ReadAsStringAsync()).Length;
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif
