#if NET10_0_OR_GREATER
using System.Net.Http;
using System.Net.Http.Json;
using LowlandTech.TinyTools.Core.Entities;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;

/// <summary>
/// One container for a CRUD journey: the API on its own ephemeral port, the app pointed at it, and
/// an API client for asserting what the server holds after the browser acts.
///
/// The assertion client is the point. A UI that updates its own store while the server disagrees is
/// a lie the page tells itself, so every journey checks the server too.
/// </summary>
public sealed class TinyToolsCrudBox : IDisposable
{
    private readonly TinyToolsApiFactory apiFactory;
    private readonly TinyToolsAppFactory appFactory;

    public TinyToolsCrudBox()
    {
        apiFactory = new TinyToolsApiFactory();
        appFactory = new TinyToolsAppFactory(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Tinytools:ApiBaseUrl"] = apiFactory.ServerAddress,
        });
    }

    /// <summary>The address the browser navigates to.</summary>
    public string AppAddress => appFactory.ServerAddress;

    /// <summary>An HTTP client against the API, for asserting server state.</summary>
    public HttpClient ApiClient() => apiFactory.CreateClient();

    /// <summary>An HTTP client against the app, for asserting what the page rendered.</summary>
    public HttpClient CreateAppClient() => appFactory.CreateClient();

    /// <summary>
    /// The deterministic readiness gate: both hosts are serving, and the API answers a list call.
    /// A caller that navigates before this returns is relying on a race.
    /// </summary>
    public async Task EnsureReadyAsync(CancellationToken cancellationToken = default)
    {
        using var client = ApiClient();
        using var response = await client.GetAsync("/api/templates", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"The API is not ready. Status={response.StatusCode}, Body={body}");
        }

        using var appClient = appFactory.CreateClient();
        using var appResponse = await appClient.GetAsync("/templates", cancellationToken);
        if (!appResponse.IsSuccessStatusCode)
        {
            var body = await appResponse.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"The app is not ready. Status={appResponse.StatusCode}, Body={body}");
        }
    }

    /// <summary>Seeds one template with one version and returns its id.</summary>
    public async Task<Guid> SeedAsync(string name = "EntityClass", CancellationToken cancellationToken = default)
    {
        var template = new Template { Id = Guid.NewGuid(), Name = name, IsActive = true };
        template.Versions.Add(new TemplateVersion
        {
            Id = Guid.NewGuid(),
            TemplateId = template.Id,
            Name = "v1",
            Content = "class ${Context.Model.Name}",
            Json = """{"Name":"Order"}""",
            Text = "class Order",
            IsActive = true,
        });

        using var client = ApiClient();
        using var response = await client.PostAsJsonAsync("/api/templates", template, cancellationToken);
        response.EnsureSuccessStatusCode();
        return template.Id;
    }

    /// <summary>Reads the templates the server currently holds.</summary>
    public async Task<List<Template>> ReadAllAsync(CancellationToken cancellationToken = default)
    {
        using var client = ApiClient();
        return await client.GetFromJsonAsync<List<Template>>("/api/templates", cancellationToken) ?? [];
    }

    public void Dispose()
    {
        appFactory.Dispose();
        apiFactory.Dispose();
    }
}
#endif
