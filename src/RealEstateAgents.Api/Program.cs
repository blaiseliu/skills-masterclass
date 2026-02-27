using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;
using Microsoft.SemanticKernel;
using RealEstateAgents.Api.Hubs;
using RealEstateAgents.Core.Agents;
using RealEstateAgents.Core.Communication;
using RealEstateAgents.Core.Orchestration;
using RealEstateAgents.Memory;
using RealEstateAgents.Compliance;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Real Estate Multi-Agent API",
        Version = "v1",
        Description = "API for property investment analysis using multi-agent AI system"
    });
});

// Add SignalR for real-time updates
builder.Services.AddSignalR();

// Add memory cache
builder.Services.AddMemoryCache();

// Add Semantic Kernel
var isTesting = builder.Configuration.GetValue<bool>("Testing:Enabled") ||
                builder.Environment.IsEnvironment("Testing");

var apiKey = builder.Configuration["OpenAI:ApiKey"] ??
             Environment.GetEnvironmentVariable("OpenAI__ApiKey");

var kernelBuilder = builder.Services.AddKernel();

if (!string.IsNullOrEmpty(apiKey))
{
    kernelBuilder.AddOpenAIChatCompletion(
        modelId: builder.Configuration["OpenAI:ModelId"] ?? "gpt-4o",
        apiKey: apiKey);
}
else if (!isTesting)
{
    throw new InvalidOperationException("OpenAI:ApiKey is required. Set the OpenAI:ApiKey configuration value or OpenAI__ApiKey environment variable.");
}

// Register core services
builder.Services.AddSingleton<MessageChannel>();
builder.Services.AddSingleton<ITelemetry, BasicTelemetry>();

// Register memory services
builder.Services.AddSingleton<KnowledgeBase>(sp =>
    new KnowledgeBase(
        Path.Combine(builder.Environment.ContentRootPath, "knowledge"),
        sp.GetRequiredService<ILogger<KnowledgeBase>>()));

// Register compliance services
builder.Services.AddSingleton<FairHousingValidator>();
builder.Services.AddSingleton<SecComplianceChecker>();
builder.Services.AddSingleton<IAuditStore, InMemoryAuditStore>();
builder.Services.AddSingleton<IPiiRedactor, PiiRedactor>();
builder.Services.AddSingleton<AuditLogger>();

// Register tools
builder.Services.AddSingleton<RealEstateAgents.Tools.FinancialCalculatorTool>();

// Register agents and orchestration
builder.Services.AddSingleton<AgentTeam>(sp =>
{
    var kernel = sp.GetRequiredService<Kernel>();
    var logger = sp.GetRequiredService<ILogger<AgentTeam>>();
    var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
    var telemetry = sp.GetRequiredService<ITelemetry>();
    var channel = sp.GetRequiredService<MessageChannel>();

    var team = new AgentTeam(channel, logger, loggerFactory, telemetry);

    // Register agents
    team.RegisterAgent(new PropertyScoutAgent(
        kernel,
        sp.GetRequiredService<ILogger<PropertyScoutAgent>>(),
        telemetry));

    team.RegisterAgent(new FinancialAnalystAgent(
        kernel,
        sp.GetRequiredService<ILogger<FinancialAnalystAgent>>(),
        telemetry));

    team.RegisterAgent(new DueDiligenceAgent(
        kernel,
        sp.GetRequiredService<ILogger<DueDiligenceAgent>>(),
        telemetry));

    team.RegisterAgent(new ComplianceAgent(
        kernel,
        sp.GetRequiredService<ILogger<ComplianceAgent>>(),
        telemetry));

    return team;
});

builder.Services.AddSingleton<WorkflowEngine>();
builder.Services.AddSingleton<SupervisorAgent>();

// Add CORS for development
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyHeader()
              .AllowAnyMethod()
              .AllowAnyOrigin();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthorization();
app.MapControllers();
app.MapHub<DealHub>("/hubs/deal");

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }))
   .WithName("HealthCheck");

app.Run();

// In-memory implementation of IAuditStore
public class InMemoryAuditStore : IAuditStore
{
    private readonly List<AuditEntry> _entries = new();
    private readonly object _lock = new();

    public Task AppendAsync(AuditEntry entry, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _entries.Add(entry);
        }
        return Task.CompletedTask;
    }

    public Task<List<AuditEntry>> GetByResourceIdAsync(string resourceId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult(_entries.Where(e => e.ResourceId == resourceId).ToList());
        }
    }

    public Task<List<AuditEntry>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult(_entries.Where(e => e.UserId == userId).ToList());
        }
    }
}

// Make Program class accessible for testing
public partial class Program { }
