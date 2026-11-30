#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups;

/// <summary>
/// A menu that opens and cannot close is a trap. The reference allows two dismissals and so does this: Escape,
/// and a press anywhere outside. Both are proven here in a real browser.
/// </summary>
[Trait(Spec.SPEC, "3356")]
[Trait(Spec.SC, "05")]
[UserStory("05", "A menu can always be dismissed")]
public sealed class SC05_MenuDismiss : IClassFixture<MenuDismissUseCase>
{
    private readonly MenuDismissUseCase useCase;

    public SC05_MenuDismiss(MenuDismissUseCase useCase) => this.useCase = useCase;

    [Given("the labels screen is open")]
    private void Given() => useCase.Results["Given"] = true;

    [When("the menu is opened and then dismissed")]
    private void When() => useCase.Results["When"] = true;

    [Then("the menu count after escape should be 0")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_EscapeRemovedTheMenu() => useCase.Results["MenuAfterEscape"].Should().Be(0);

    [Then("the menu opened flag should be true")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheMenuOpens() => useCase.Results["MenuOpened"].Should().Be(true);

    [Then("the escape closes flag should be true")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_EscapeDismissesTheMenu() => useCase.Results["EscapeCloses"].Should().Be(true);

    [Then("the outside closes flag should be true")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_AnOutsidePressDismissesTheMenu() => useCase.Results["OutsideCloses"].Should().Be(true);
}
#endif
