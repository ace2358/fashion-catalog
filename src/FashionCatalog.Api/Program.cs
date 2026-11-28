using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using FashionCatalog.Api.Middleware;
using FashionCatalog.Api.Options;
using FashionCatalog.Application;
using FashionCatalog.Application.Common.Errors;
using FashionCatalog.Infrastructure;
using FashionCatalog.Infrastructure.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Request bodies are limited to 1 MB (JSON); the image upload action raises its own limit to ~5 MB.
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 1024 * 1024);

// ---------- Services ----------

builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers(options =>
    {
        // Keep "Async" in action names, so CreatedAtAction(nameof(GetByIdAsync)) finds the action.
        options.SuppressAsyncSuffixInActionNames = false;
        // A body that cannot be read already reports the JSON error; skip the extra
        // "The request field is required." error MVC would add for the null parameter.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(options =>
    {
        // Do not echo serializer messages (they contain .NET type names); the error key still
        // holds the JSON path of the bad value, e.g. "$.colour".
        options.AllowInputFormatterExceptionMessages = false;
        ConfigureJson(options.JsonSerializerOptions);
    });

// The built-in OpenAPI generator reads these (minimal-API) JSON options, not the MVC ones above.
// Same settings in both places, so the OpenAPI document matches the real JSON (enums as strings).
builder.Services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));

// Every error response (exceptions, model binding, bare 404/405) is a ProblemDetails with these fields.
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
        context.ProblemDetails.Extensions.TryAdd("traceId",
            Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);

        // Model-binding errors (bad JSON, unknown property, missing field) come from [ApiController],
        // not from our handler; give them the same code as FluentValidation errors.
        if (context.ProblemDetails is HttpValidationProblemDetails)
        {
            context.ProblemDetails.Extensions.TryAdd("code", ErrorCodes.ValidationFailed);
        }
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

// Request logging goes first (outermost), so it logs the FINAL status code written by the exception
// handler (e.g. 412 at Information). Placed after UseExceptionHandler, it would see the exception
// passing through and log every handled 4xx as a 500 error.
app.UseSerilogRequestLogging();
app.UseExceptionHandler();   // -> GlobalExceptionHandler
app.UseStatusCodePages();    // empty 404/405 responses get a ProblemDetails body too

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

static void ConfigureJson(JsonSerializerOptions options)
{
    // camelCase is the ASP.NET Core default; enums as strings; unknown JSON properties -> 400.
    options.Converters.Add(new JsonStringEnumConverter());
    options.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    // Numbers must be JSON numbers ("price": 199000, not "199000").
    options.NumberHandling = JsonNumberHandling.Strict;
    // The serializer enforces C# nullability: a missing required property or a null for a
    // non-nullable one is a 400 before any of our code runs.
    options.RespectNullableAnnotations = true;
    options.RespectRequiredConstructorParameters = true;
}

// Lets WebApplicationFactory<Program> in the test project reach this class.
public partial class Program;
