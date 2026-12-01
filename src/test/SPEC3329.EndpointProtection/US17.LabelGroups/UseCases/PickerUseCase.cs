#if NET10_0_OR_GREATER
using System.Net.Http;
using System.Net.Http.Json;
using LowlandTech.TinyTools.Core.Entities;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.Hosting;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US15.CrudJourneys.UseCases;
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

/// <summary>
/// Drives the label picker in the template drawer: open it, search it, choose a label, and prove the choice
/// reached the server. Also proves the exclusivity rule through the UI, because that is where a user meets it.
/// </summary>
public sealed class PickerUseCase : IAsyncLifetime
{
    private TinyToolsCrudBox? box;

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    public async ValueTask InitializeAsync()
    {
        box = new TinyToolsCrudBox();

        // A template carrying two labels from one exclusive group and one from a shared group.
        var template = new Template { Id = Guid.NewGuid(), Name = "Pickered", IsActive = true };
        template.Versions.Add(new TemplateVersion
        {
            Id = Guid.NewGuid(),
            TemplateId = template.Id,
            Name = "v1",
            Content = "x",
            Json = "{}",
            IsActive = true,
        });

        var exclusiveGroup = new TemplateLabelGroup
        {
            Id = Guid.NewGuid(), Name = "Priority", Type = "Points", Exclusive = true,
        };
        var sharedGroup = new TemplateLabelGroup
        {
            Id = Guid.NewGuid(), Name = "Kind", Type = "Kind", Exclusive = false,
        };

        template.Labels.Add(new TemplateLabel
        {
            Id = Guid.NewGuid(), Title = "High", Value = 3, GroupId = exclusiveGroup.Id, Group = exclusiveGroup,
        });
        template.Labels.Add(new TemplateLabel
        {
            Id = Guid.NewGuid(), Title = "Feature", Value = 1, GroupId = sharedGroup.Id, Group = sharedGroup,
        });

        // Low is in the catalogue but not applied here: the journey chooses it to prove that an exclusive
        // choice replaces what is applied. Seeding it applied would make the same click a removal.
        var catalogue = new Template { Id = Guid.NewGuid(), Name = "Catalogue", IsActive = true };
        catalogue.Labels.Add(new TemplateLabel
        {
            Id = Guid.NewGuid(), Title = "Low", Value = 1, GroupId = exclusiveGroup.Id, Group = exclusiveGroup,
        });

        using (var client = box.ApiClient())
        {
            // An anonymous shape, not the entity: the entity carries back-references that serialize as
            // cycles, which is why a POST of the object graph never reached the API.
            var body = new
            {
                id = template.Id,
                name = template.Name,
                isActive = template.IsActive,
                versions = template.Versions.Select(version => new
                {
                    id = version.Id,
                    templateId = template.Id,
                    name = version.Name,
                    content = version.Content,
                    json = "{}",
                    isActive = true,
                }),
                labels = template.Labels.Select(label => new
                {
                    id = label.Id,
                    title = label.Title,
                    color = label.Color,
                    value = label.Value,
                    groupId = label.GroupId,
                    isDefault = label.IsDefault,
                    group = label.Group is null ? null : new
                    {
                        id = label.Group.Id,
                        name = label.Group.Name,
                        type = label.Group.Type,
                        exclusive = label.Group.Exclusive,
                        formula = label.Group.Formula,
                    },
                }),
            };

            using var response = await client.PostAsJsonAsync("/api/templates", body);
            Results["Seeded"] = response.IsSuccessStatusCode;

            // The catalogue template carries the label the journey will choose.
            using var catalogueBody = await client.PostAsJsonAsync("/api/templates", new
            {
                id = catalogue.Id,
                name = catalogue.Name,
                isActive = true,
                versions = Array.Empty<object>(),
                labels = catalogue.Labels.Select(label => new
                {
                    id = label.Id,
                    title = label.Title,
                    color = label.Color,
                    value = label.Value,
                    groupId = label.GroupId,
                    isDefault = label.IsDefault,
                    group = label.Group is null ? null : new
                    {
                        id = label.Group.Id,
                        name = label.Group.Name,
                        type = label.Group.Type,
                        exclusive = label.Group.Exclusive,
                        formula = label.Group.Formula,
                    },
                }),
            });
            Results["CatalogueSeeded"] = catalogueBody.IsSuccessStatusCode;
            var all = await client.GetFromJsonAsync<List<Template>>("/api/templates");
            Results["ApiTitles"] = string.Join(",", all!.SelectMany(t => t.Labels).Select(l => l.Title));
            Results["SeedBody"] = await response.Content.ReadAsStringAsync();
        }

        if (!CrudJourneyUseCase.BrowsersInstalled(out var reason))
        {
            Results["SkipReason"] = reason;
            return;
        }

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        var page = await browser.NewPageAsync(new BrowserNewPageOptions { ViewportSize = new() { Width = 1600, Height = 900 } });

        var circuit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frames = 0;
        page.WebSocket += (_, socket) =>
        {
            if (!socket.Url.Contains("/_blazor", StringComparison.Ordinal)) return;
            socket.FrameReceived += (_, _) =>
            {
                if (Interlocked.Increment(ref frames) >= 2) circuit.TrySetResult();
            };
        };

        await page.GotoAsync($"{box.AppAddress}/templates");
        await circuit.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Results["SeededId"] = template.Id;
        Results["ApiLabels"] = (await box.ReadAllAsync()).FirstOrDefault(t => t.Id == template.Id)?.Labels.Count ?? -1;
        var bodyText = await page.Locator("body").InnerTextAsync();
        Results["BodyText"] = bodyText[..Math.Min(400, bodyText.Length)];
        // The card is looked for without throwing: a missing card is the thing under diagnosis, and an
        // exception out of the fixture would hide the reason instead of reporting it.
        var card = page.Locator($"[data-template-id='{template.Id}']");
        try
        {
            await card.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 8000 });
            Results["CardVisible"] = true;
        }
        catch (TimeoutException)
        {
            Results["CardVisible"] = false;
            Results["BodyText"] = (await page.Locator("body").InnerTextAsync()).Replace("\n", " | ").Replace("\r", "");
            return;
        }

        await card.ClickAsync();
        await page.Locator("[data-slot='drawer']").WaitForAsync(new() { State = WaitForSelectorState.Visible });

        Results["TriggerPresent"] = await page.Locator("[data-slot='label-picker-trigger']").CountAsync() == 1;

        await page.Locator("[data-slot='label-picker-trigger']").ClickAsync();
        await page.Locator("[data-slot='label-picker-menu']").WaitForAsync(new() { State = WaitForSelectorState.Visible });
        Results["MenuOpens"] = true;

        Results["RowsBeforeSearch"] = await page.Locator("[data-slot='label-picker-row']").CountAsync();
        Results["RowTitles"] = string.Join(",", await page.Locator("[data-slot='label-picker-row']").AllInnerTextsAsync());

        await page.Locator("[data-slot='label-picker-search']").FillAsync("Fea");
        await page.WaitForFunctionAsync("() => document.querySelectorAll('[data-slot=label-picker-row]').length === 1");

        // Record what the field actually holds, and whether the menu survived the fill.
        Results["SearchValue"] = await page.Locator("[data-slot='label-picker-search']").InputValueAsync();
        Results["MenuAfterFill"] = await page.Locator("[data-slot='label-picker-menu']").CountAsync();
        Results["RowsAfterSearch"] = await page.Locator("[data-slot='label-picker-row']").CountAsync();
        var html = await page.Locator("[data-slot='label-picker-menu']").EvaluateAsync<string>("e => e.innerHTML");
        Results["PickerHtml"] = html.Replace("\n", " ").Substring(0, Math.Min(600, html.Length));

        // Choosing Low from the exclusive group must replace High, not add to it.
        await page.Locator("[data-slot='label-picker-search']").FillAsync("");
        await page.WaitForFunctionAsync("() => document.querySelectorAll('[data-slot=label-picker-row]').length === 3");
        await page.Locator("[data-slot='label-picker-row']", new() { HasTextString = "Low" }).First.ClickAsync();
        // The API call is made from the server-side Blazor circuit, so it is not a browser-network
        // response. The updated trigger is rendered only after the awaited save completes.
        try
        {
            await page.WaitForFunctionAsync("() => { const labels = [...document.querySelectorAll('[data-slot=labels] .wi-chip')].map(e => e.textContent.trim()); return labels.some(x => x.includes('Low')) && labels.some(x => x.includes('Feature')) && labels.every(x => !x.includes('High')); }",
                null, new() { Timeout = 5000 });
        }
        catch (TimeoutException)
        {
            var body = (await page.Locator("body").InnerTextAsync()).Replace("\r", "").Replace("\n", " | ");
            var screenshot = Path.Combine(Path.GetTempPath(), "tinytools-label-picker-failure.png");
            await page.ScreenshotAsync(new() { Path = screenshot });
            throw new InvalidOperationException($"Label selection did not finish. Body={body}; Screenshot={screenshot}");
        }

        // The store dispatch renders optimistically while the awaited API update is in flight.
        // Wait for the persisted state before reading it; the DOM changing alone is not proof.
        var persisted = await WaitForPersistedLabelsAsync(template.Id);
        Results["HasHigh"] = persisted.Labels.Any(label => label.Title == "High");
        Results["HasLow"] = persisted.Labels.Any(label => label.Title == "Low");
        Results["HasFeature"] = persisted.Labels.Any(label => label.Title == "Feature");

        var shot = Path.Combine(Path.GetTempPath(), "tinytools-label-picker.png");
        await page.ScreenshotAsync(new() { Path = shot });
        Results["Screenshot"] = shot;
    }

    private async Task<Template> WaitForPersistedLabelsAsync(Guid templateId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        Template? last = null;
        while (DateTime.UtcNow < deadline)
        {
            last = (await box!.ReadAllAsync()).FirstOrDefault(template => template.Id == templateId);
            if (last is not null
                && last.Labels.Any(label => label.Title == "Low")
                && last.Labels.All(label => label.Title != "High"))
                return last;

            await Task.Delay(50);
        }

        throw new TimeoutException($"The API did not persist the picker choice. Labels: {string.Join(",", last?.Labels.Select(label => label.Title) ?? [])}");
    }

    public async ValueTask DisposeAsync()
    {
        box?.Dispose();
        await Task.CompletedTask;
    }
}
#endif
