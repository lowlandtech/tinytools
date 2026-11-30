#if NET10_0_OR_GREATER
using System.Net.Http.Json;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

/// <summary>
/// A diagnostic for the box itself: seed through the box's API client, then read the same list back from the
/// app's own host. If those two disagree, the seed never reached the instance the browser sees.
/// </summary>
public sealed class BoxAgreementUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();

        Results["Seeded"] = await box.SeedAsync("Agreement");

        using (var api = box.ApiClient())
        {
            var direct = await api.GetFromJsonAsync<List<LowlandTech.TinyTools.Core.Entities.Template>>("/api/templates");
            Results["ApiCount"] = direct?.Count ?? -1;
        }

        using (var app = box.CreateAppClient())
        {
            var page = await app.GetStringAsync("/templates");
            Results["AppShowsEmpty"] = page.Contains("No templates yet", StringComparison.Ordinal);
            Results["AppShowsAgreement"] = page.Contains("Agreement", StringComparison.Ordinal);
        }
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif
