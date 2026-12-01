using LowlandTech.TinyTools.Workflows;

namespace LowlandTech.TinyTools.Frontend.Features.Workflows;

// ── data ──
public record WorkflowsLoaded(IReadOnlyList<Workflow> Workflows);
public record WorkflowFailed(string Error);

// ── selection ──
public record WorkflowSelected(Guid? WorkflowId);
public record WorkflowOpened(Workflow Workflow, WorkflowDefinitionDocument Document, Guid? VersionId);

// ── step editing ──
public record WorkflowStepAdded(WorkflowStep Step);
public record WorkflowStepUpdated(int Index, WorkflowStep Step);
public record WorkflowStepRemoved(int Index);
public record WorkflowStepMoved(int From, int To);
public record WorkflowStepOpened(int? Index);

// ── naming ──
public record WorkflowRenamed(string Name);

// ── save ──
public record WorkflowSaveStarted;
public record WorkflowSaved;
