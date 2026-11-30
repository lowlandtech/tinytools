#if NET10_0_OR_GREATER
using System.Net.Http;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US14.HomeJourney.Hosting;

/// <summary>
/// One disposable container for an end-to-end journey: it boots the app on a real Kestrel port and
/// exposes the address a browser navigates to.
///
/// This follows the AppBox shape the other lanes use. What is adapted for Tinytools: those lanes
/// boot an API over a shared in-memory SQLite database and inject its TestServer handler as the
/// app's HttpClient. Tinytools' app reaches the template API through a configured
/// <c>Tinytools:ApiBaseUrl</c>, so the box configures that address instead of injecting a handler.
/// The difference is recorded so the next reader does not assume a shared database exists here.
/// </summary>
public sealed class TinyToolsAppBox : IAsyncDisposable, IDisposable
{
    private readonly TinyToolsAppFactory appFactory;

    public TinyToolsAppBox(IReadOnlyDictionary<string, string?>? settings = null)
    {
        // The app refuses to start without an API address. A journey that renders the shell does
        // not need a live API, so an unroutable loopback port makes the failure mode "the list is
        // empty" rather than "the host will not boot".
        var configuration = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Tinytools:ApiBaseUrl"] = "http://127.0.0.1:1",
        };

        if (settings is not null)
            foreach (var (key, value) in settings) configuration[key] = value;

        appFactory = new TinyToolsAppFactory(configuration);
    }

    /// <summary>The address a browser navigates to — Playwright's <c>BaseURL</c>.</summary>
    public string AppAddress => appFactory.ServerAddress;

    /// <summary>An HTTP client against the app, for assertions that do not need a browser.</summary>
    public HttpClient CreateClient() => appFactory.CreateClient();

    /// <summary>
    /// The deterministic readiness gate. Once this returns the host is serving; a caller that
    /// navigates before it is relying on a race. No retry loop and no sleep: a host that is not
    /// ready is a failure to report, not something to wait out.
    /// </summary>
    public async Task EnsureReadyAsync(CancellationToken cancellationToken = default)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/templates", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
                $"The app is not ready. Status={response.StatusCode}, Body={body}");
        }
    }

    public void Dispose() => appFactory.Dispose();

    public async ValueTask DisposeAsync()
    {
        await appFactory.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}
#endif
