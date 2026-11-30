#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage.UseCases;

/// <summary>Owns an isolated app and browser for the version editor page scenario.</summary>
public sealed class VersionEditorTabsUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;
    private IPlaywright? playwright;
    private IBrowser? browser;
    private bool executed;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);
    public IPage Page { get; private set; } = null!;
    public string AppAddress => box!.AppAddress;
    public TaskCompletionSource CircuitConnected { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();
        await box.SeedAsync("Tabbed template");
        playwright = await Playwright.CreateAsync();
        browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        Page = await browser.NewPageAsync();
        var frames = 0;
        Page.WebSocket += (_, socket) =>
        {
            if (!socket.Url.Contains("/_blazor", StringComparison.Ordinal)) return;
            socket.FrameReceived += (_, _) =>
            {
                if (Interlocked.Increment(ref frames) >= 2) CircuitConnected.TrySetResult();
            };
        };
    }

    public async Task RunOnceAsync(Func<Task> given, Func<Task> when)
    {
        if (executed) return;
        await given();
        await when();
        executed = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (browser is not null) await browser.DisposeAsync();
        playwright?.Dispose();
        box?.Dispose();
    }
}
#endif
