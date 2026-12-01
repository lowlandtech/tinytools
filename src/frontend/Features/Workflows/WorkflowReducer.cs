using LowlandTech.TinyTools.Workflows;

namespace LowlandTech.TinyTools.Frontend.Features.Workflows;

/// <summary>
/// The workflow reducer: a pure function of state and action.
///
/// Nothing here touches the network or a clock, so a test can dispatch and read the result with no wait. That is
/// what keeps the component tests free of timers.
/// </summary>
public static class WorkflowReducer
{
    public static WorkflowState Reduce(WorkflowState state, object action) => action switch
    {
        WorkflowsLoaded a => state with
        {
            Workflows = a.Workflows,
            IsLoading = false,
            Error = null,
        },

        WorkflowFailed a => state with { IsLoading = false, IsSaving = false, Error = a.Error },

        WorkflowSelected a => state with { SelectedId = a.WorkflowId, Document = null, Steps = [], OpenStepIndex = null },

        WorkflowOpened a => state with
        {
            SelectedId = a.Workflow.Id,
            // The opened workflow joins the list if it is not there yet: Selected reads from the list, so without
            // this an opened workflow would have an id and resolve to nothing.
            Workflows = state.Workflows.Any(item => item.Id == a.Workflow.Id)
                ? state.Workflows
                : [.. state.Workflows, a.Workflow],
            Document = a.Document,
            Steps = a.Document.Steps,
            Name = a.Document.Name ?? a.Workflow.Name,
            CurrentVersionId = a.VersionId,
            OpenStepIndex = null,
            IsDirty = false,
            Error = null,
        },

        WorkflowStepAdded a => state with
        {
            Steps = [.. state.Steps, a.Step],
            // A step just added is the one the user wants to fill in.
            OpenStepIndex = state.Steps.Count,
            IsDirty = true,
        },

        WorkflowStepUpdated a => state with
        {
            Steps = Replace(state.Steps, a.Index, a.Step),
            IsDirty = true,
        },

        WorkflowStepRemoved a => state with
        {
            Steps = Remove(state.Steps, a.Index),
            OpenStepIndex = null,
            IsDirty = true,
        },

        WorkflowStepMoved a => state with
        {
            Steps = Move(state.Steps, a.From, a.To),
            // The open row follows the step the user was editing, not the position it used to hold.
            OpenStepIndex = state.OpenStepIndex == a.From ? a.To : state.OpenStepIndex,
            IsDirty = true,
        },

        WorkflowStepOpened a => state with { OpenStepIndex = a.Index },

        WorkflowRenamed a => state with { Name = a.Name, IsDirty = true },

        WorkflowSaveStarted => state with { IsSaving = true, Error = null },

        WorkflowSaved => state with { IsSaving = false, IsDirty = false, Error = null },

        _ => state,
    };

    private static IReadOnlyList<WorkflowStep> Replace(
        IReadOnlyList<WorkflowStep> steps, int index, WorkflowStep step)
    {
        if (index < 0 || index >= steps.Count) return steps;

        var next = steps.ToList();
        next[index] = step;
        return next;
    }

    private static IReadOnlyList<WorkflowStep> Remove(IReadOnlyList<WorkflowStep> steps, int index) =>
        index < 0 || index >= steps.Count
            ? steps
            : [.. steps.Where((_, position) => position != index)];

    /// <summary>
    /// Moves a step, which is what reordering is.
    ///
    /// A move out of range is ignored rather than clamped: clamping would silently reorder to somewhere the user did
    /// not ask for.
    /// </summary>
    private static IReadOnlyList<WorkflowStep> Move(IReadOnlyList<WorkflowStep> steps, int from, int to)
    {
        if (from < 0 || from >= steps.Count || to < 0 || to >= steps.Count || from == to) return steps;

        var next = steps.ToList();
        var step = next[from];
        next.RemoveAt(from);
        next.Insert(to, step);
        return next;
    }
}
