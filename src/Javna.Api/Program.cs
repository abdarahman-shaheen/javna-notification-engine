using System.Text.Json.Serialization;
using Javna.Api.Endpoints;
using Javna.Api.Infrastructure;
using Javna.Application;
using Javna.Infrastructure;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Application & Infrastructure layers
builder.Services
    .AddApplicationServices()
    .AddInfrastructure(builder.Configuration, runInitializer: builder.Environment.IsDevelopment());

// Error handling (RFC 7807)
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
{
    ctx.ProblemDetails.Instance = $"{ctx.HttpContext.Request.Method} {ctx.HttpContext.Request.Path}";
    ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// OpenAPI & Swagger UI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Javna CPaaS Notification Engine API",
        Version = "v1",
        Description = "Enterprise-grade CPaaS notification dispatch API using Clean Architecture, MediatR, and Azure services."
    });

    options.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Description = "API Key authentication header. Example: 'dev-api-key-0001'",
        Name = MessageEndpoints.ApiKeyHeader,
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "ApiKeyScheme"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "ApiKey"
                },
                Scheme = "ApiKeyScheme",
                Name = MessageEndpoints.ApiKeyHeader,
                In = ParameterLocation.Header
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Javna CPaaS API v1");
        c.RoutePrefix = "swagger";
        c.DocumentTitle = "Javna CPaaS API Documentation";
    });
    app.MapOpenApi();
}

// Redirect root to Swagger UI for instant developer access
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.MapMessageEndpoints();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }))
   .WithTags("Health")
   .WithName("HealthCheck")
   .WithSummary("API Health check");

app.Run();
