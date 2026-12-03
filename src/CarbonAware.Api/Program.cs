using CarbonAware.Infrastructure;
using CarbonAware.Infrastructure.Ingestion;
using CarbonAware.Infrastructure.Neso;
using CarbonAware.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Secrets come from configuration (environment variables, user secrets or Key Vault), never from code.
var connectionString = builder.Configuration.GetConnectionString("Sql")
    ?? throw new InvalidOperationException("Set ConnectionStrings:Sql (for example via the ConnectionStrings__Sql environment variable).");

// Neso:BaseUrl is only set by end-to-end tests, which point the API at a local stub.
builder.Services.AddCarbonAwareInfrastructure(connectionString, NesoBaseAddress.From(builder.Configuration));

// Optional timer that keeps ingesting while the process runs. Off by default (see IngestionBackgroundService).
var backgroundMinutes = builder.Configuration.GetValue<int>("Ingestion:BackgroundIntervalMinutes");
if (backgroundMinutes > 0)
{
    builder.Services.AddHostedService(sp => new IngestionBackgroundService(
        sp.GetRequiredService<IServiceScopeFactory>(),
        TimeSpan.FromMinutes(backgroundMinutes),
        sp.GetRequiredService<ILogger<IngestionBackgroundService>>()));
}
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddDbContextCheck<CarbonDbContext>();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Carbon-Aware Energy API", Version = "v1" });
    // XML comments on the controllers become the descriptions shown in Swagger.
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "CarbonAware.Api.xml"));
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(allowedOrigins).AllowAnyHeader().WithMethods("GET")));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();

// The built Angular app lives in wwwroot, so the browser sees one origin and needs no CORS.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseSwagger();
app.UseSwaggerUI(o => o.SwaggerEndpoint("/swagger/v1/swagger.json", "v1"));
app.MapControllers();
app.MapHealthChecks("/health");

// Order matters: an unknown /api path must stay a 404, not turn into the app's HTML page.
app.MapFallback("/api/{**rest}", () => Results.NotFound());
// Any other unknown path is an Angular route (for example /planner after a browser refresh).
app.MapFallbackToFile("index.html");

app.Run();

/// <summary>Exposed so integration tests can start the app with <c>WebApplicationFactory</c>.</summary>
public partial class Program;
