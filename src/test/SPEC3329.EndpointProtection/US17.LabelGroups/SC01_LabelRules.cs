#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Frontend.Features.Templates.Workspace;
using LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups.UseCases;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US17.LabelGroups;

/// <summary>
/// The three rules the label model implies, each of which the reference enforces rather than documents:
/// exclusivity replaces while choosing, a group's value is computed from its labels, and a default applies
/// only when nothing else from its group does.
/// </summary>
[Trait(Spec.SPEC, "3356")]
[Trait(Spec.SC, "01")]
[UserStory("01", "Labels belong to groups that carry values, exclusivity and a formula")]
public sealed class SC01_LabelRules : IClassFixture<LabelRulesUseCase>
{
    private readonly LabelRulesUseCase useCase;

    public SC01_LabelRules(LabelRulesUseCase useCase)
    {
        this.useCase = useCase;
        useCase.RunOnce(Given, When);
    }

    [Given("label groups with formulas and exclusivity rules")]
    private void Given()
    {
        useCase.Cases["Sum"] = LabelGroupFormula.Describe(
            LabelRulesUseCase.Group(),
            [LabelRulesUseCase.Label("One", 1), LabelRulesUseCase.Label("Two", 2)]);

        useCase.Cases["Count"] = LabelGroupFormula.Evaluate(
            LabelRulesUseCase.Group(formula: LabelGroupFormula.CountLabels),
            [LabelRulesUseCase.Label("One", 5), LabelRulesUseCase.Label("Two", 7)]);

        var high = LabelRulesUseCase.Label("High", 3);
        var low = LabelRulesUseCase.Label("Low", 1);
        var exclusive = LabelSelection.Toggle([high], low, [LabelRulesUseCase.Group(exclusive: true)]);
        var shared = LabelSelection.Toggle([high], low, [LabelRulesUseCase.Group(exclusive: false)]);

        useCase.Cases["ExclusiveCount"] = exclusive.Count;
        useCase.Cases["ExclusiveNewest"] = exclusive[0].Title == "Low";
        useCase.Cases["SharedCount"] = shared.Count;

        var normal = LabelRulesUseCase.Label("Normal", 1, isDefault: true);
        var applied = LabelRulesUseCase.Label("High", 3);
        var standsIn = LabelSelection.Effective([], [normal, applied], [LabelRulesUseCase.Group()]);
        var wins = LabelSelection.Effective([applied], [normal, applied], [LabelRulesUseCase.Group()]);

        useCase.Cases["DefaultStandsIn"] = standsIn[0].Title == "Normal";
        useCase.Cases["AppliedCount"] = wins.Count;
        useCase.Cases["AppliedWins"] = wins[0].Title == "High";
    }

    [When("each rule is applied to a set of labels")]
    private void When() => useCase.Cases["When"] = true;

    [Then("the sum should be exact")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheGroupValueIsComputedFromItsLabels() => useCase.Cases["Sum"].Should().Be("3pts");

    [Then("the count should be two")]
    [Trait("UAC", "02"), Fact]
    public void UAC02_ACountFormulaIgnoresTheValues() => useCase.Cases["Count"].Should().Be("2");

    [Then("the exclusive set should have count 1")]
    [Trait("UAC", "03"), Fact]
    public void UAC03_ExclusivityKeepsOneLabel() => useCase.Cases["ExclusiveCount"].Should().Be(1);

    [Then("the exclusive newest should be true")]
    [Trait("UAC", "04"), Fact]
    public void UAC04_ExclusivityReplacesWithTheNewest() => useCase.Cases["ExclusiveNewest"].Should().Be(true);

    [Then("the shared set should have count 2")]
    [Trait("UAC", "05"), Fact]
    public void UAC05_ANonExclusiveGroupKeepsBoth() => useCase.Cases["SharedCount"].Should().Be(2);

    [Then("the default stands in should be true")]
    [Trait("UAC", "06"), Fact]
    public void UAC06_ADefaultAppliesWhenNothingElseDoes() => useCase.Cases["DefaultStandsIn"].Should().Be(true);

    [Then("the applied applies should be true")]
    [Trait("UAC", "07"), Fact]
    public void UAC07_AnAppliedLabelSuppressesTheDefault() => useCase.Cases["AppliedWins"].Should().Be(true);

    [Then("the applied set should have count 1")]
    [Trait("UAC", "08"), Fact]
    public void UAC08_TheAppliedSetHoldsOneLabel() => useCase.Cases["AppliedCount"].Should().Be(1);
}
#endif
