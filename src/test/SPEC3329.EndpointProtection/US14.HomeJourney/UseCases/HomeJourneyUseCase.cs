#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US14.HomeJourney.Hosting;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US14.HomeJourney.UseCases;

/// <summary>
/// Boots the app once for the journey and keeps the address.
///
/// Readiness is the box's own deterministic gate, so the scenario never waits for the host: by the
/// time a browser is constructed the address is already serving.
/// </summary>
public sealed class HomeJourneyUseCase : IAsyncLifetime
{
    private TinyToolsAppBox? box;

    public Dictionary<string, object?> Cases { get; } = new(StringComparer.Ordinal);

    public string? AppAddress => box?.AppAddress;

    public int Runs { get; private set; }

    public void RunOnce(Action given, Action when)
    {
        if (Runs++ > 0) return;
        given();
        when();
    }

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsAppBox();
        Cases["AppAddress"] = box.AppAddress;
        await box.EnsureReadyAsync();
        Cases["Ready"] = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (box is not null) await box.DisposeAsync();
        box = null;
    }
}
#endif
