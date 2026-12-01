#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Frontend.Features.Workflows;
using LowlandTech.TinyTools.Workflows;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US20.WorkflowAuthoring.UseCases;

/// <summary>
/// Captures the states the step editor passes through, so each fact asserts one result.
///
/// Ordering, refusal and dirty tracking are the rules a user experiences, and each is a pure reducer transition -
/// so they are proven in milliseconds rather than through a browser.
/// </summary>
public sealed class WorkflowAuthoringUseCase
{
    private bool captured;

    public Dictionary<string, WorkflowState> Cases { get; } = new(StringComparer.Ordinal);

    public static WorkflowStep TemplateStep(string id, string template) => new()
    {
        Id = id,
        Type = "template",
        Template = template,
        Output = "out.txt",
        When = "always",
        Item = "item",
    };

    public static WorkflowStep CommandStep(string id, string command) => new()
    {
        Id = id,
        Type = "command",
        Command = command,
        Args = ["hi"],
        WorkingDirectory = ".",
        When = "always",
        Item = "item",
    };

    public void Capture()
    {
        lock (Cases)
        {
            if (captured) return;

            var document = new WorkflowDefinitionDocument { Name = "Release" };
            var workflow = new Workflow { Id = Guid.NewGuid(), Name = "Release" };

            // A document with one step, opened for editing.
            var opened = WorkflowReducer.Reduce(
                new WorkflowState(),
                new WorkflowOpened(workflow, document, Guid.NewGuid()));

            // Append a template step, then a command step: the mixed, ordered list.
            var withTemplate = WorkflowReducer.Reduce(opened, new WorkflowStepAdded(TemplateStep("one", "Greeting")));
            var withBoth = WorkflowReducer.Reduce(withTemplate, new WorkflowStepAdded(CommandStep("two", "echo")));

            Cases["Opened"] = opened;
            Cases["WithTemplate"] = withTemplate;
            Cases["WithBoth"] = withBoth;

            // Reorder: move the command step to the front.
            Cases["Reordered"] = WorkflowReducer.Reduce(withBoth, new WorkflowStepMoved(1, 0));

            // Remove the first step.
            Cases["Removed"] = WorkflowReducer.Reduce(withBoth, new WorkflowStepRemoved(0));

            // Update a step's command in place.
            var edited = CommandStep("two", "printf");
            Cases["Updated"] = WorkflowReducer.Reduce(withBoth, new WorkflowStepUpdated(1, edited));

            // A command step with no command must refuse saving.
            var invalid = WorkflowReducer.Reduce(
                opened, new WorkflowStepAdded(new WorkflowStep { Id = "bad", Type = "command", When = "always" }));
            Cases["Invalid"] = invalid;

            // An unknown step type must also refuse.
            var unknown = WorkflowReducer.Reduce(
                opened, new WorkflowStepAdded(new WorkflowStep { Id = "odd", Type = "telepathy" }));
            Cases["Unknown"] = unknown;

            // Empty document refuses.
            Cases["Empty"] = opened;

            captured = true;
        }
    }

    public WorkflowState Case(string key) => Cases.TryGetValue(key, out var value)
        ? value
        : throw new InvalidOperationException(
            $"The capture did not record '{key}'. Recorded keys: {string.Join(", ", Cases.Keys)}.");
}
#endif
