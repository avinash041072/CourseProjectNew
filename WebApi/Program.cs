// ----------------------
// Required namespaces
// ----------------------
using Asp.Versioning;                 // API versioning support
using Asp.Versioning.Builder;         // For building API version sets
using Microsoft.AspNetCore.Mvc.ApiExplorer; // API description and exploration for versioning
using Microsoft.EntityFrameworkCore;  // EF Core for database operations
using System.Text.Json;               // JSON serialization
using WebApi.Data;                     // Project-specific data layer
using WebApi.Endpoints;                // Minimal API endpoint mapping extensions
using WebApi.Models;                   // Entity models
using WebApi.Results;                  // API response models or result handlers

// ----------------------
// Create the WebApplication builder
// ----------------------
var builder = WebApplication.CreateBuilder(args);

// ----------------------
// Configure Database Context
// ----------------------
// Adds EF Core DbContext to the DI container using SQL Server.
// The connection string is retrieved from appsettings.json ("CompanyManagement").
builder.Services.AddDbContext<CompanyDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("CompanyManagement"));
});

// ----------------------
// Add global problem details handling
// ----------------------
// Automatically formats error responses according to RFC 7807 Problem Details standard.
builder.Services.AddProblemDetails();

// ----------------------
// Register application services
// ----------------------
// These are your repository interfaces and implementations.
// Transient lifetime means a new instance is created each time it's requested.
builder.Services.AddTransient<IEmployeesRepository, EmployeesEFRepository>();
builder.Services.AddTransient<IDepartmentsRepository, DepartmentsEFRepository>();

// ----------------------
// Configure OpenAPI (Swagger) for version v1
// ----------------------
// ShouldInclude specifies that only API descriptions with GroupName = "v1" will be included.
builder.Services.AddOpenApi("v1", options =>
{
    options.ShouldInclude(new ApiDescription { GroupName = "v1" });
});

// ----------------------
// Configure OpenAPI (Swagger) for version v2
// ----------------------
builder.Services.AddOpenApi("v2", options =>
{
    options.ShouldInclude(new ApiDescription { GroupName = "v2" });
});

// ----------------------
// Configure API Versioning
// ----------------------
// - Assumes default version when not specified in the request.
// - Default version is set to 1.0
// - Reports available API versions in response headers
// - Supports versioning via query string, request header, or media type
builder.Services.AddApiVersioning(options =>
{
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.DefaultApiVersion = new Asp.Versioning.ApiVersion(1, 0);
    options.ReportApiVersions = true;

    // Reads API version from multiple sources
    ApiVersionReader.Combine(
        new QueryStringApiVersionReader("api-version"), // e.g., ?api-version=1.0
        new HeaderApiVersionReader("X-Version"),        // e.g., X-Version: 1.0
        new MediaTypeApiVersionReader("ver")            // e.g., Content-Type: application/json; ver=1.0
    );
})
.AddApiExplorer(); // Required for Swagger/OpenAPI generation

// ----------------------
// Build the application pipeline
// ----------------------
var app = builder.Build();

// ----------------------
// Define API Version Set
// ----------------------
// Groups API endpoints into a set that supports v1 and v2.
ApiVersionSet apiVersionSet = app.NewApiVersionSet()
    .HasApiVersion(new Asp.Versioning.ApiVersion(1))
    .HasApiVersion(new Asp.Versioning.ApiVersion(2))
    .ReportApiVersions()
    .Build();

// ----------------------
// Configure middleware for different environments
// ----------------------
if (!app.Environment.IsDevelopment())
{
    // Production: Global exception handler
    app.UseExceptionHandler();
}
else
{
    // Development: Enable Swagger/OpenAPI UI
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        // Link Swagger UI to versioned API definitions
        options.SwaggerEndpoint("/openapi/v1.json", "Department Management API v1");
        options.SwaggerEndpoint("/openapi/v2.json", "Department Management API v2");
    });
}

// ----------------------
// Middleware for showing status code pages
// ----------------------
app.UseStatusCodePages();

// ----------------------
// Map Minimal API endpoints
// ----------------------
// Maps Employee endpoints (no version set)
// Maps Department endpoints (versioned)
app.MapEmployeeEndpoints();
app.MapDepartmentEndpoints(apiVersionSet);

// ----------------------
// Run the application
// ----------------------
app.Run();
