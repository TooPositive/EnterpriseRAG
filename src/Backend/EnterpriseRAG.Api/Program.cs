using DotNetEnv;
using EnterpriseRAG.AI;
using EnterpriseRAG.Api.Endpoints;
using EnterpriseRAG.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Load .env file from solution root (for local development)
// In Docker, env vars are passed directly via docker-compose
// .env uses .NET convention: AzureAI__Endpoint, AzureAI__ApiKey, etc.
Env.TraversePath().Load();

// Add environment variables to configuration
// This picks up both .env (via DotNetEnv) and Docker env vars
builder.Configuration.AddEnvironmentVariables();

// Add services to the container
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Enterprise RAG API",
        Version = "v1",
        Description = "RAG-powered AI Operations Agent API",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "Enterprise RAG Team"
        }
    });
});

// Add CORS for Angular frontend
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Add layer services
builder.Services.AddAIServices(builder.Configuration);
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Enterprise RAG API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseCors();
app.UseHttpsRedirection();

// Map API endpoints
app.MapChatEndpoints();
app.MapDocumentEndpoints();
app.MapEvalEndpoints();
app.MapMetricsEndpoints();
app.MapHealthEndpoints();

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy", Timestamp = DateTime.UtcNow }))
    .WithName("HealthCheck")
    .WithTags("System");

// API info endpoint
app.MapGet("/api/info", () => Results.Ok(new
{
    Name = "Enterprise RAG API",
    Version = "1.0.0",
    Description = "RAG-powered AI Operations Agent"
}))
.WithName("GetApiInfo")
.WithTags("System");

app.Run();

// Make Program class accessible for integration tests
public partial class Program { }
