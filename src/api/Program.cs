using LowlandTech.TinyTools.Api.Authorization;
using LowlandTech.TinyTools.Api.Domain;
using LowlandTech.TinyTools.Api.Endpoints;
using LowlandTech.TinyTools.Api.Services;
using LowlandTech.TinyTools.Core.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options => options.DescribeApiKey());
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<MalformedRequestExceptionHandler>();

// One connection string, two providers: a Npgsql string when it names a host,
// SQLite otherwise, which is what a developer and the tests use.
builder.Services.AddDbContext<TinyToolsDbContext>(options =>
{
    options.ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning));
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (connectionString is not null && connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase))
        options.UseNpgsql(connectionString);
    else
        options.UseSqlite(connectionString ?? "Data Source=tinytools.db");
});

builder.Services.AddSingleton<ITemplateExecutor, TemplateExecutor>();
builder.Services.AddScoped<ITemplateLibrary, TemplateService>();
builder.Services.AddApiKeyPolicy();
builder.Services.AddSingleton<CallerProvenanceLog>();
builder.Services.AddSingleton<EnforcementObservationLog>();
builder.Services.AddSingleton<IdempotencyStore>();
builder.Services.AddSingleton<RateLimitWindow>();
builder.Services.AddSingleton<StoreBreaker>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseMiddleware<CallerProvenanceMiddleware>();
app.UseMiddleware<EnforcementObservationMiddleware>();
app.UseMiddleware<ApiVersionMiddleware>();
// The order is the contract: authorization, then the limit, then the store breaker, then the handler.
app.UseMiddleware<RateLimitMiddleware>();
app.UseMiddleware<StoreBreakerMiddleware>();
app.UseStatusCodePages();
app.UseAuthorization();

// The OpenAPI document and the page that renders it share one gate, deliberately: Scalar pointed
// at a document that does not exist renders an empty shell, which is worse than no page because it
// looks like a broken API. Both are development-only until someone decides a public host may
// advertise its whole surface, which is a deployment-security choice rather than a code change.
//
// The page is mapped here, in the standalone host, and never in TinyToolsApiPlugin: when this
// package is composed, the host owns "/" for its own UI (the backend maps MapFallbackToFile
// "index.html"), so a plugin that claimed the root would break the application it joined.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/", options =>
    {
        options
            .WithTitle("LowlandTech TinyTools template API")
            .WithOpenApiRoutePattern("/openapi/{documentName}.json");
    });
}

app.MapTemplateEndpoints();

// The standalone development host and the composed package use the same
// provider-aware migration history on the selected connection.
using (var scope = app.Services.CreateScope())
{
    var database = scope.ServiceProvider.GetRequiredService<TinyToolsDbContext>();
    await TinyToolsLegacySchemaMigration.ApplyAsync(database, CancellationToken.None);
    await database.Database.MigrateAsync();
}

await app.RunAsync();

/// <summary>The entry point the integration tests host.</summary>
public partial class Program
{
}
/// <summary>
/// A marker for the test host: <c>WebApplicationFactory&lt;T&gt;</c> binds to a type in the entry
/// assembly, and a top-level <c>Program</c> is internal.
/// </summary>
public sealed class TinyToolsApiMarker;
