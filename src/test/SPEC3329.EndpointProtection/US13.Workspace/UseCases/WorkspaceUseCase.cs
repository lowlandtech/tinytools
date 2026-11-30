#if NET10_0_OR_GREATER
namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace.UseCases;

/// <summary>
/// The captured results of the workspace scenario.
///
/// This type is the xUnit class fixture, not a field of the scenario: xUnit constructs the
/// scenario once per fact, so a fixture-scoped instance is what lets the Given/When steps run
/// once and every fact read the same captured state.
/// </summary>
public sealed class WorkspaceUseCase
{
    private bool executed;

    public Dictionary<string, object?> Cases { get; } = new(StringComparer.Ordinal);

    public void RunOnce(Action given, Action when)
    {
        lock (Cases)
        {
            if (executed) return;
            given();
            when();
            executed = true;
        }
    }
}
#endif
