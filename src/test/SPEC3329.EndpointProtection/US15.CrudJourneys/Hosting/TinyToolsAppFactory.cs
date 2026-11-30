#if NET10_0_OR_GREATER
extern alias app;

using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;

/// <summary>
/// A WebApplicationFactory for the Tinytools Blazor app, following the dual-host pattern the other
/// lanes use: a TestServer host for WAF internals, plus a real Kestrel host on an ephemeral port so
/// a browser can connect.
///
/// A TestServer alone has no socket, so Playwright cannot reach it. That is the whole reason this
/// type exists rather than using <c>WebApplicationFactory</c> against the app directly.
/// </summary>
public sealed class TinyToolsAppFactory : WebApplicationFactory<app::TinyToolsAppMarker>
{
    private readonly IReadOnlyDictionary<string, string?> settings;
    private IHost? kestrelHost;

    public TinyToolsAppFactory(IReadOnlyDictionary<string, string?> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        this.settings = settings;
    }

    /// <summary>
    /// The real Kestrel address, suitable as Playwright's <c>BaseURL</c>. Touching it starts the
    /// host, so a caller cannot navigate to an unstarted server.
    /// </summary>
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
        foreach (var (key, value) in settings)
            if (value is not null) builder.UseSetting(key, value);
    }

    /// <summary>
    /// Builds both hosts and reads the address Kestrel actually bound, rather than assuming one,
    /// because port 0 is assigned by the host.
    /// </summary>
    protected override IHost CreateHost(IHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // 1) The WAF host: provides CreateClient(), Services and the disposal contract.
        var testHost = builder.UseEnvironment("Development").Build();
        testHost.Start();

        // 2) The host a browser connects to.
        builder.ConfigureWebHost(webHost =>
        {
            // Bind Kestrel directly. UseUrls alone loses to the factory\rquote s own configuration,
            // which left the server running with no published address; Listen is what actually
            // opens the socket, and PreferHostingUrls keeps the hosting URL from overriding it.
            webHost.UseKestrel(options => options.Listen(IPAddress.Loopback, 0));
            webHost.UseEnvironment("Development");
            webHost.UseStaticWebAssets();
        });

        kestrelHost = builder.Build();
        kestrelHost.Start();

        // 3) Read the bound address Kestrel actually assigned for port 0.
        //
        // A 50 ms poll bounded by a 5 s deadline, which is the canonical shape the other lanes use
        // and is inside this lane's timer allowance. It is also necessary rather than lazy: reading
        // the feature once after Start() returned gave an empty address set on every attempt, so
        // the port is published just after the call returns. The loop is bounded and throws with
        // the observed state, so it can only ever add a short delay - never hang a run.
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
                $"The Kestrel host started but published no bound address within 5 seconds. "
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
        }

        base.Dispose(disposing);
    }
}
#endif
