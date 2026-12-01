using System.Net;
using System.Net.Http.Json;
using LowlandTech.TinyTools.Core.Abstractions;
using LowlandTech.TinyTools.Core.Entities;

namespace LowlandTech.TinyTools.Frontend.Services.Http;

/// <summary>
/// The store's data path: the same library contract the server implements, over
/// HTTP. The page never talks to a <see cref="HttpClient"/> itself, so a stubbed
/// transport is enough to prove the store.
/// </summary>
public sealed class HttpTemplateLibrary(HttpClient client) : ITemplateLibrary
{
    /// <summary>The route prefix the server serves the library under.</summary>
    public const string RoutePrefix = "/api/templates";

    public async Task<List<Template>> ListAsync(CancellationToken ct = default) =>
        await client.GetFromJsonAsync<List<Template>>(RoutePrefix, ct) ?? [];

    public async Task<Template?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var response = await client.GetAsync($"{RoutePrefix}/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Template>(ct);
    }

    public async Task<Template> CreateAsync(Template template, CancellationToken ct = default)
    {
        var response = await client.PostAsJsonAsync(RoutePrefix, template, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Template>(ct)
               ?? throw new InvalidOperationException("The server accepted the template but returned no body.");
    }

    public async Task<Template?> UpdateAsync(Template template, CancellationToken ct = default)
    {
        // TemplateLabel and TemplateLabelGroup carry inverse navigation collections. Posting the
        // entities directly creates a JSON cycle when the workspace saves selected labels. The
        // update contract only consumes the template fields and label identities, so send that
        // bounded shape and flatten group metadata without its back-reference.
        var update = new
        {
            template.Id,
            template.Name,
            template.IsActive,
            Labels = template.Labels.Select(label => new
            {
                label.Id,
                label.Title,
                label.Color,
                label.Value,
                label.GroupId,
                label.IsDefault,
                Group = label.Group is { } group
                    ? new { group.Id, group.Name, group.Type, group.Exclusive, group.Formula }
                    : null,
            }),
        };

        var response = await client.PutAsJsonAsync($"{RoutePrefix}/{template.Id}", update, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Template>(ct);
    }

    public async Task<TemplateVersion?> CreateVersionAsync(Guid templateId, TemplateVersionDraft draft, CancellationToken ct = default)
    {
        var response = await client.PostAsJsonAsync($"{RoutePrefix}/{templateId}/versions", draft, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TemplateVersion>(ct);
    }

    public async Task<bool> SetVersionDefaultAsync(Guid templateId, Guid versionId, TemplateVersionDefaultChange change, CancellationToken ct = default)
    {
        var response = await client.PutAsJsonAsync($"{RoutePrefix}/{templateId}/versions/{versionId}/default", change, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return false;
        response.EnsureSuccessStatusCode();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var response = await client.DeleteAsync($"{RoutePrefix}/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return false;
        response.EnsureSuccessStatusCode();
        return true;
    }

    public async Task<TemplateValidation?> ValidateVersionAsync(Guid versionId, CancellationToken ct = default)
    {
        var response = await client.PostAsync($"{RoutePrefix}/versions/{versionId}/validate", null, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        if (response.StatusCode == HttpStatusCode.BadRequest)
            throw new InvalidOperationException(await ReadErrorAsync(response, ct));
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TemplateValidation>(ct);
    }

    /// <summary>
    /// Renders a template body against its data and returns the produced text.
    ///
    /// The engine runs on the server, so the UI never parses a template itself: a refusal is the
    /// engine's own message, surfaced as an exception the caller can show.
    /// </summary>
    public async Task<string> RenderAsync(string template, string json, CancellationToken ct = default)
    {
        var response = await client.PostAsJsonAsync($"{RoutePrefix}/render", new { template, json }, ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadErrorAsync(response, ct));

        var body = await response.Content.ReadFromJsonAsync<RenderBody>(ct);
        return body?.Output ?? string.Empty;
    }

    private sealed record RenderBody(string? Output);

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ErrorBody>(ct);
            if (!string.IsNullOrWhiteSpace(problem?.Error)) return problem!.Error;
        }
        catch (NotSupportedException)
        {
            // A body that is not JSON falls through to the status text.
        }

        return response.ReasonPhrase ?? "The server refused the request.";
    }

    private sealed record ErrorBody(string? Error);
}
