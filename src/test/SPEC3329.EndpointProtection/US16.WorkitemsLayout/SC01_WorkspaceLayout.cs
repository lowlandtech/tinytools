#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US16.WorkitemsLayout.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US16.WorkitemsLayout;

/// <summary>
/// The templates workspace is arranged as the workitems manager is, proven in a real browser.
/// </summary>
[Trait(Spec.SPEC, "3355")]
[Trait(Spec.SC, "01")]
[UserStory("01", "The templates workspace uses the workitems manager layout")]
public sealed class SC01_WorkspaceLayout : IClassFixture<LayoutCaptureUseCase>
{
    private readonly LayoutCaptureUseCase useCase;

    public SC01_WorkspaceLayout(LayoutCaptureUseCase useCase) => this.useCase = useCase;

    [Given("the workspace is open with templates seeded")]
    private void Given() => useCase.Results["Given"] = true;

    [When("a card is clicked to open the drawer")]
    private void When() => useCase.Results["When"] = true;

    [Then("the card count should be 9")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheListIsPaged() => useCase.Results["Cards"].Should().Be(9);

    [Then("the pager text should contain a page marker")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_ThePagerReportsPosition() => useCase.Results["PagerText"]!.ToString().Should().Contain("1 /");

    [Then("the pager text should contain the item count")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_ThePagerReportsTheTotal() => useCase.Results["PagerText"]!.ToString().Should().Contain("items");

    [Then("the drawer should be open")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_ClickingACardOpensTheDrawer() => useCase.Results["HasDrawer"].Should().Be(true);

    [Then("the splitter should be present")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_TheSplitterIsPresent() => useCase.Results["HasSplitter"].Should().Be(true);

    [Then("the labels section should be present")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_TheLabelsSectionIsPresent() => useCase.Results["HasLabels"].Should().Be(true);

    [Then("the screenshot should be written")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_TheCaptureWasWritten() => File.Exists((string)useCase.Results["Screenshot"]!).Should().BeTrue();

    [Then("the list width increase after dragging should be true")]
    [Trait("UAC", "08"), Fact]
    public void UAC08_DraggingTheSplitterResizesTheList() => useCase.Results["ListWidthIncreasedAfterDrag"].Should().Be(true);

    [Then("the split percent at lower bound should be 25")]
    [Trait("UAC", "09"), Fact]
    public void UAC09_TheMinimumWidthIsEnforced() => useCase.Results["SplitPercentAtLowerBound"].Should().Be("25");

    [Then("the split percent at upper bound should be 80")]
    [Trait("UAC", "10"), Fact]
    public void UAC10_TheMaximumWidthIsEnforced() => useCase.Results["SplitPercentAtUpperBound"].Should().Be("80");

    [Then("the split percent after keyboard should be 78")]
    [Trait("UAC", "11"), Fact]
    public void UAC11_TheSplitterSupportsKeyboardResize() => useCase.Results["SplitPercentAfterKeyboard"].Should().Be("78");

    [Then("the search input after Enter should be empty")]
    [Trait("UAC", "12"), Fact]
    public void UAC12_EnterClearsTheCommandBarSearch() => ((string)useCase.Results["SearchInputAfterEnter"]!).Should().BeEmpty();
}
#endif
