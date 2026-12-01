#if NET10_0_OR_GREATER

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

    /// <summary>
    /// Waits until the switch reports the expected state, then confirms it against the server once.
    ///
    /// The previous version polled every 100 ms and read the whole catalogue on each pass - up to 100 server
    /// requests in one call, against a limit of 60 per minute. It also called <c>IsCheckedAsync</c>, which a
    /// `button[role=switch]` does not support.
    ///
    /// Playwright's retrying assertion replaces the loop: it re-reads the attribute without a request, so waiting
    /// costs nothing and the server is read exactly once, at the end.
    /// </summary>
    public async Task WaitForDefaultAsync(bool expected)
    {
        var control = Page.Locator("[data-slot='version-default']");

        // Playwright's own retrying wait, expressed as a locator state rather than a timer the test owns: it
        // re-reads the attribute until the state holds and issues no request to the API while waiting.
        await Page.Locator($"[data-slot='version-default'][aria-checked='{(expected ? "true" : "false")}']")
            .WaitForAsync(new() { Timeout = 10000, State = WaitForSelectorState.Attached });

        await control.WaitForAsync(new() { Timeout = 10000, State = WaitForSelectorState.Visible });

        // One confirmation read, after the control agrees.
        var template = (await Box.ReadAllAsync()).Single(item => item.Id == TemplateId);
        var active = template.Versions.Where(version => version.IsActive).ToList();

        if (active.Count != (expected ? 1 : 0))
            throw new InvalidOperationException(
                $"The switch reports {expected} but the server holds {active.Count} active versions.");

        if (expected && active[0].Name != "v10")
            throw new InvalidOperationException(
                $"The switch reports default but the server's active version is {active[0].Name}, not v10.");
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
