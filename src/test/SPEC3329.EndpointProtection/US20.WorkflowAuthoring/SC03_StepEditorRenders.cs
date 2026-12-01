#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Frontend.Features.Workflows;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US20.WorkflowAuthoring;

/// <summary>
/// The step editor on its own, with no host.
///
/// The browser journey could not tell whether the component rendered at all or rendered empty. Rendering it directly
/// answers that in milliseconds: this fact is why the host-side defect - an unresolved component tag - was findable.
/// </summary>
[Trait(Spec.SPEC, "3362")]
[Trait(Spec.SC, "03")]
[UserStory("03", "The step editor renders the ordered steps it is handed")]
public sealed class SC03_StepEditorRenders
{
    [Given("an editor handed two steps")]
    [When("it renders")]
    [Then("both rows should be present")]
    [Trait("UAC", "01"), Fact]
    public void UAC01_TheEditorRendersItsRows() => RowsFor(TwoSteps()).Should().Be(2);

    private static WorkflowStep[] TwoSteps() =>
    [
        new WorkflowStep { Id = "one", Type = "template", Template = "G", When = "always", Item = "item" },
        new WorkflowStep { Id = "two", Type = "command", Command = "echo", When = "always", Item = "item" },
    ];

    private static int RowsFor(WorkflowStep[] steps)
    {
        using var context = new BunitContext();
        context.Services.AddSingleton(new WorkflowStore());

        var cut = context.Render<WorkflowStepEditor>(parameters => parameters
            .Add(component => component.Steps, steps));

        return cut.FindAll("[data-slot='step-row']").Count;
    }
}
#endif
