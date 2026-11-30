#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3316.Templates.US02.TemplatesPage.UseCases;

/// <summary>Owns the isolated app and browser used by the template version-management journey.</summary>
public sealed class VersionManagementUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;
    private IPlaywright? playwright;
    private IBrowser? browser;
    private readonly object runSync = new();
    private Task? execution;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);
    public IPage Page { get; private set; } = null!;
    public Guid TemplateId { get; set; }
    public TinyToolsCrudBox Box => box ?? throw new InvalidOperationException("The test box is not initialized.");
    public string AppAddress => Box.AppAddress;
    public TaskCompletionSource CircuitConnected { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();
        await box.EnsureReadyAsync();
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

    public Task RunOnceAsync(Func<Task> given, Func<Task> when)
    {
        lock (runSync)
        {
            return execution ??= RunCoreAsync(given, when);
        }
    }

    private static async Task RunCoreAsync(Func<Task> given, Func<Task> when)
    {
        await given();
        await when();
    }

    public async Task WaitForDefaultAsync(bool expected)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            var template = (await Box.ReadAllAsync()).Single(item => item.Id == TemplateId);
            if (template.Versions.Count(version => version.IsActive) == (expected ? 1 : 0)
                && (!expected || template.Versions.Single(version => version.IsActive).Name == "v10")
                && await Page.Locator("[data-slot='version-default']").IsCheckedAsync() == expected) return;
            await Task.Delay(100);
        }
        throw new TimeoutException($"The server did not persist the expected default state: {expected}.");
    }

    public Task WaitForPageAsync(string page) => Page.GetByText(page, new() { Exact = false }).First.WaitForAsync();

    public async ValueTask DisposeAsync()
    {
        if (browser is not null) await browser.DisposeAsync();
        playwright?.Dispose();
        box?.Dispose();
    }
}
#endif
