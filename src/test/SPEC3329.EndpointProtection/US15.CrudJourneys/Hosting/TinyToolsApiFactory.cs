#if NET10_0_OR_GREATER

using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;

/// <summary>
/// A WebApplicationFactory for the Tinytools API with the same dual-host shape as the app factory:
/// a TestServer host for WAF internals plus a real Kestrel host on an ephemeral port, because the
/// browser reaches the API over a socket during a journey.
///
/// Each factory gets its own SQLite file, so two journeys in one process cannot see each other's
/// data.
/// </summary>
public sealed class TinyToolsApiFactory : WebApplicationFactory<TinyToolsApiMarker>
{
    private readonly string databasePath;
    private IHost? kestrelHost;

    public TinyToolsApiFactory()
    {
        databasePath = Path.Combine(Path.GetTempPath(), $"tinytools-e2e-{Guid.NewGuid():N}.db");
    }

    public string ServerAddress
    {
        get
        {
            EnsureStarted();
            return ClientOptions.BaseAddress.ToString().TrimEnd('/');
        }
    }

    private void EnsureStarted()
    {
        if (kestrelHost is null) using (CreateDefaultClient()) { }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={databasePath}");
        // An empty key is the development default the host already ships; a journey is not the
        // place to test authentication, which has its own protection scenarios.
        builder.UseSetting("Tinytools:ApiKey", string.Empty);
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var testHost = builder.UseEnvironment("Development").Build();
        testHost.Start();

        builder.ConfigureWebHost(webHost =>
        {
            webHost.UseKestrel(options => options.Listen(IPAddress.Loopback, 0));
            webHost.UseEnvironment("Development");
            webHost.UseStaticWebAssets();
        });

        kestrelHost = builder.Build();
        kestrelHost.Start();

        // The port is published just after Start() returns, so a short bounded poll is required.
        // 50 ms inside a 5 s deadline, which throws rather than hanging.
        var server = kestrelHost.Services.GetRequiredService<IServer>();
        var feature = server.Features.Get<IServerAddressesFeature>();

        Uri? bound = null;
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (DateTime.UtcNow < deadline && bound is null)
        {
            bound = feature?.Addresses?
                .Select(address => new Uri(address))
                .FirstOrDefault(uri => uri.IsAbsoluteUri && uri.Port != 0);

            if (bound is null) Thread.Sleep(50);
        }

        if (bound is null)
            throw new InvalidOperationException(
                $"The API Kestrel host published no bound address within 5 seconds. "
                + $"Addresses: {string.Join(", ", feature?.Addresses ?? [])}");

        ClientOptions.BaseAddress = bound;
        return testHost;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            kestrelHost?.Dispose();
            kestrelHost = null;

            try
            {
                if (File.Exists(databasePath)) File.Delete(databasePath);
            }
            catch (IOException)
            {
                // A locked file on a slow runner is not worth failing a test over; the temp
                // directory is cleaned by the machine.
            }
        }

        base.Dispose(disposing);
    }
}
#endif
