using System.Diagnostics;
using System.Text.Json.Serialization;
using FashionCatalog.Api.Middleware;
using FashionCatalog.Api.Options;
using FashionCatalog.Application;
using FashionCatalog.Infrastructure;
using FashionCatalog.Infrastructure.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ---------- Services ----------

builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // camelCase is the ASP.NET Core default; enums as strings; unknown JSON properties -> 400.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    });

// Every error response (exceptions, model binding, bare 404/405) is a ProblemDetails with these fields.
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
        context.ProblemDetails.Extensions.TryAdd("traceId",
            Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddOpenApi();

builder.Services.AddOptions<CorsPolicyOptions>()
    .Bind(builder.Configuration.GetSection(CorsPolicyOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
var corsOptions = builder.Configuration.GetSection(CorsPolicyOptions.SectionName).Get<CorsPolicyOptions>()
                  ?? new CorsPolicyOptions();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(corsOptions.AllowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("ETag", "Location"))); // the React app must be able to read these

// ---------- Pipeline ----------

var app = builder.Build();

app.UseExceptionHandler();   // -> GlobalExceptionHandler
app.UseStatusCodePages();    // empty 404/405 responses get a ProblemDetails body too
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    // Apply migrations and seed demo data on startup (Development only).
    await app.Services.InitializeDatabaseAsync();

    app.MapOpenApi();              // /openapi/v1.json (built-in generator)
    app.UseSwaggerUI(options =>     // /swagger (UI only; it renders the built-in document)
    {
        options.SwaggerEndpoint("/openapi/v1.json", "FashionCatalog API v1");
    });
}

app.UseStaticFiles();        // wwwroot/uploads/... product images
app.UseCors();

app.MapControllers();
app.MapHealthChecks("/health");

await app.RunAsync();

// Lets WebApplicationFactory<Program> in the test project reach this class.
public partial class Program;
