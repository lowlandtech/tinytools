namespace LowlandTech.TinyTools.Api.Endpoints;

/// <summary>
/// The workflow resource surface.
///
/// It mirrors <see cref="TemplateEndpoints"/> deliberately - same group, same policy, same route shape - so a client
/// that has learned the template API has learned this one. The one thing it adds is a route that reads a single
/// exact version, because that is what the CLI must name before it runs anything.
/// </summary>
public static class WorkflowEndpoints
{
    /// <summary>Maps the workflow resources in the standalone development host.</summary>
    public static void MapWorkflowEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/workflows")
            .RequireAuthorization(ApiKeyPolicy.Name)
            .WithTags("Workflows");

        MapWorkflowEndpoints(group);
    }

    /// <summary>Maps the handlers into a route group.</summary>
    public static void MapWorkflowEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/", ListWorkflows)
            .WithName("ListWorkflows")
            .WithDescription("List every workflow with its version summaries.");

        group.MapGet("/{id:guid}", GetWorkflow)
            .WithName("GetWorkflow")
            .WithDescription("Read one workflow with its version summaries.");

        group.MapPost("/", CreateWorkflow)
            .WithName("CreateWorkflow")
            .WithDescription("Create a workflow with its first version.");

        group.MapPost("/{id:guid}/versions", AppendVersion)
            .WithName("AppendWorkflowVersion")
            .WithDescription("Append an immutable version to a workflow.");

        group.MapGet("/{id:guid}/versions/{versionId:guid}", GetVersion)
            .WithName("GetWorkflowVersion")
            .WithDescription("Read one exact workflow version, payload included.");

        group.MapPut("/{id:guid}/versions/{versionId:guid}/default", SetDefaultVersion)
            .WithName("SetWorkflowDefaultVersion")
            .WithDescription("Make one version the default, clearing every sibling.");

        group.MapDelete("/{id:guid}/default", ClearDefaultVersion)
            .WithName("ClearWorkflowDefaultVersion")
            .WithDescription("Remove the default marker from every version.");
    }

    private static async Task<IResult> ListWorkflows(WorkflowService service, CancellationToken ct) =>
        Results.Ok((await service.ListAsync(ct)).Select(ToResponse));

    private static async Task<IResult> GetWorkflow(Guid id, WorkflowService service, CancellationToken ct)
    {
        var workflow = await service.GetAsync(id, ct);
        return workflow is null ? Results.NotFound() : Results.Ok(ToResponse(workflow));
    }

    private static async Task<IResult> CreateWorkflow(
        CreateWorkflowRequest request, WorkflowService service, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Refusal("A workflow name is required.");

        try
        {
            var workflow = await service.CreateAsync(request.Name, request.Definition, ct);
            return Results.Created($"/api/workflows/{workflow.Id}", ToResponse(workflow));
        }
        catch (WorkflowDefinitionException exception)
        {
            // A refused payload is the caller's mistake, not a server fault: 400 with the reason.
            return Refusal(exception.Message);
        }
    }

    private static async Task<IResult> AppendVersion(
        Guid id, CreateWorkflowVersionRequest request, WorkflowService service, CancellationToken ct)
    {
        try
        {
            var version = await service.AppendVersionAsync(id, request.Name, request.Definition, ct);

            return version is null
                ? Results.NotFound()
                : Results.Created($"/api/workflows/{id}/versions/{version.Id}", ToVersionResponse(version));
        }
        catch (WorkflowDefinitionException exception)
        {
            return Refusal(exception.Message);
        }
    }

    private static async Task<IResult> GetVersion(
        Guid id, Guid versionId, WorkflowService service, CancellationToken ct)
    {
        var version = await service.GetVersionAsync(id, versionId, ct);
        return version is null ? Results.NotFound() : Results.Ok(ToVersionResponse(version));
    }

    private static async Task<IResult> SetDefaultVersion(
        Guid id, Guid versionId, WorkflowService service, CancellationToken ct)
    {
        var workflow = await service.SetDefaultVersionAsync(id, versionId, ct);
        return workflow is null ? Results.NotFound() : Results.Ok(ToResponse(workflow));
    }

    private static async Task<IResult> ClearDefaultVersion(
        Guid id, WorkflowService service, CancellationToken ct)
    {
        var workflow = await service.ClearDefaultVersionAsync(id, ct);
        return workflow is null ? Results.NotFound() : Results.Ok(ToResponse(workflow));
    }

    /// <summary>A documented refusal, so a caller is told what to fix rather than shown a 500.</summary>
    private static IResult Refusal(string reason) =>
        Results.Problem(reason, statusCode: StatusCodes.Status400BadRequest, title: "The workflow definition was refused.");

    private static WorkflowResponse ToResponse(Workflow workflow) => new(
        workflow.Id,
        workflow.Name,
        workflow.IsActive,
        [.. workflow.Versions
            .OrderBy(version => version.Name, StringComparer.Ordinal)
            .Select(version => new WorkflowVersionSummaryResponse(
                version.Id, version.Name, version.IsActive, version.CreatedAt))],
        workflow.Versions.FirstOrDefault(version => version.IsActive)?.Id);

    private static WorkflowVersionResponse ToVersionResponse(WorkflowVersion version) => new(
        version.Id,
        version.WorkflowId,
        version.Name,
        version.IsActive,
        version.CreatedAt,
        version.Definition);
}
