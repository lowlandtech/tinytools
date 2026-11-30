#if NET10_0_OR_GREATER
using LowlandTech.TinyTools.Core.Entities;

namespace LowlandTech.TinyTools.Tests.SPEC3329.EndpointProtection.US13.Workspace;

/// <summary>The template set the workspace scenarios render, kept out of the scenario bodies.</summary>
internal static class WorkspaceFixture
{
    /// <summary>One template with one version, carrying content, data and text.</summary>
    public static Template WithOneVersion(Guid? templateId = null, Guid? versionId = null)
    {
        var template = new Template
        {
            Id = templateId ?? Guid.NewGuid(),
            Name = "EntityClass",
            IsActive = true,
        };

        template.Versions.Add(new TemplateVersion
        {
            Id = versionId ?? Guid.NewGuid(),
            TemplateId = template.Id,
            Name = "v1",
            Content = "class ${Name}",
            Json = """{"Name":"Order"}""",
            Text = "the entity body",
            IsActive = true,
            IsValid = true,
        });

        return template;
    }

    /// <summary>A template whose version carries no validation verdict yet.</summary>
    public static Template WithUnvalidatedVersion() => WithOneVersion();
}
#endif
