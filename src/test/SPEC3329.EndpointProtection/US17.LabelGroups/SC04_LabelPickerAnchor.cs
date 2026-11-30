#if NET10_0_OR_GREATER
using Microsoft.Playwright;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups;

[Trait(Spec.SPEC, "3356")]
[Trait(Spec.SC, "04")]
[UserStory("03", "A label is chosen with the picker and applied through the exclusivity rule")]
public sealed class SC04_LabelPickerAnchor : IAsyncLifetime
{
    private IPlaywright? playwright;
    private IBrowser? browser;
    private IPage? page;
    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    [Given("the drawer's picker markup and stylesheet are loaded")]
    private async Task GivenAsync()
    {
        playwright = await Playwright.CreateAsync();
        browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        page = await browser.NewPageAsync();
        await page.SetContentAsync("""
            <aside class="wi-pane-side" style="width:700px;height:600px">
              <h3 class="wi-side-label">LABELS</h3>
              <div class="wi-picker" data-slot="label-picker">
                <button class="wi-btn wi-picker-trigger" data-slot="label-picker-trigger">Add label</button>
                <div class="wi-picker-menu" data-slot="label-picker-menu" style="display:flex">
                  <input class="wi-input wi-picker-input" placeholder="Search labels">
                </div>
              </div>
            </aside>
            """);
        var stylesheet = Path.Combine(AppContext.BaseDirectory, "wi.css");
        await page.AddStyleTagAsync(new() { Content = await File.ReadAllTextAsync(stylesheet) });
    }

    [When("the menu position is measured against its trigger")]
    private async Task WhenAsync()
    {
        Results["MenuAlignedToTrigger"] = await page!.EvaluateAsync<bool>("""
            () => {
                const trigger = document.querySelector('[data-slot="label-picker-trigger"]').getBoundingClientRect();
                const picker = document.querySelector('[data-slot="label-picker"]').getBoundingClientRect();
                const menu = document.querySelector('[data-slot="label-picker-menu"]').getBoundingClientRect();
                return Math.abs(picker.right - trigger.right) <= 1
                    && Math.abs(menu.left - trigger.left) <= 1
                    && menu.top >= trigger.bottom;
            }
            """);
    }

    public async ValueTask InitializeAsync()
    {
        await GivenAsync();
        await WhenAsync();
    }

    [Then("MenuAlignedToTrigger should be true")]
    [Trait("UAC", "11"), Fact]
    public void UAC11_MenuAlignsWithTrigger() => ((bool)Results["MenuAlignedToTrigger"]!).Should().BeTrue();

    public async ValueTask DisposeAsync()
    {
        if (browser is not null) await browser.CloseAsync();
        playwright?.Dispose();
    }
}
#endif
