using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using RealEstateAgents.Core.Communication;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Core.Agents;

/// <summary>
/// Base class for all real estate analysis agents.
/// </summary>
public abstract class BaseRealEstateAgent
{
    protected readonly Kernel Kernel;
    protected readonly ILogger Logger;
    protected readonly ITelemetry Telemetry;

    protected BaseRealEstateAgent(Kernel kernel, ILogger logger, ITelemetry telemetry)
    {
        Kernel = kernel;
        Logger = logger;
        Telemetry = telemetry;
    }

    /// <summary>
    /// Unique name of the agent.
    /// </summary>
    public abstract string Name { get; }

    /// <summary>
    /// Human-readable role description.
    /// </summary>
    public abstract string Role { get; }

    /// <summary>
    /// System prompt for the LLM.
    /// </summary>
    public abstract string SystemPrompt { get; }

    /// <summary>
    /// Current status of the agent.
    /// </summary>
    public AgentStatus Status { get; set; } = AgentStatus.Idle;

    /// <summary>
    /// Process a message and return a response.
    /// </summary>
    public abstract Task<AgentResponse> ProcessAsync(
        AgentMessage message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Call the LLM with the given prompt.
    /// </summary>
    protected async Task<string> CallLlmAsync(
        string userMessage,
        Dictionary<string, object>? variables = null,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var args = new KernelArguments
            {
                ["input"] = userMessage
            };

            if (variables != null)
            {
                foreach (var kvp in variables)
                {
                    args[kvp.Key] = kvp.Value;
                }
            }

            var fullPrompt = $"{SystemPrompt}\n\n{userMessage}";
            var result = await Kernel.InvokePromptAsync(fullPrompt, args, cancellationToken: cancellationToken);

            var response = result.ToString();

            Telemetry.RecordSuccess(Name, stopwatch.Elapsed);
            Logger.LogDebug("Agent {Name} completed LLM call in {Ms}ms", Name, stopwatch.ElapsedMilliseconds);

            return response;
        }
        catch (Exception ex)
        {
            Telemetry.RecordFailure(Name, ex);
            Logger.LogError(ex, "Agent {Name} failed during LLM call", Name);
            throw;
        }
    }

    /// <summary>
    /// Call the LLM with structured output.
    /// </summary>
    protected async Task<T?> CallLlmStructuredAsync<T>(
        string userMessage,
        Dictionary<string, object>? variables = null,
        CancellationToken cancellationToken = default) where T : class
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var args = new KernelArguments
            {
                ["input"] = userMessage
            };

            if (variables != null)
            {
                foreach (var kvp in variables)
                {
                    args[kvp.Key] = kvp.Value;
                }
            }

            var fullPrompt = $"{SystemPrompt}\n\n{userMessage}";
            var result = await Kernel.InvokePromptAsync<T>(fullPrompt, args, cancellationToken: cancellationToken);

            Telemetry.RecordSuccess(Name, stopwatch.Elapsed);

            return result;
        }
        catch (Exception ex)
        {
            Telemetry.RecordFailure(Name, ex);
            Logger.LogError(ex, "Agent {Name} failed during structured LLM call", Name);
            throw;
        }
    }
}

public enum AgentStatus
{
    Idle,
    Busy,
    Error
}

/// <summary>
/// Response from an agent.
/// </summary>
public class AgentResponse
{
    public string AgentName { get; init; } = "";
    public object? Output { get; init; }
    public decimal Confidence { get; init; }
    public bool Success { get; init; } = true;
    public string? ErrorMessage { get; init; }
    public List<string> Flags { get; init; } = new();
    public long ExecutionTimeMs { get; init; }

    public static AgentResponse SuccessResponse(string agentName, object output, decimal confidence, long executionTimeMs = 0)
    {
        return new AgentResponse
        {
            AgentName = agentName,
            Output = output,
            Confidence = confidence,
            Success = true,
            ExecutionTimeMs = executionTimeMs
        };
    }

    public static AgentResponse FailureResponse(string agentName, string errorMessage)
    {
        return new AgentResponse
        {
            AgentName = agentName,
            Success = false,
            ErrorMessage = errorMessage,
            Confidence = 0
        };
    }
}

/// <summary>
/// Telemetry interface for agent metrics.
/// </summary>
public interface ITelemetry
{
    void RecordSuccess(string agentName, TimeSpan duration);
    void RecordFailure(string agentName, Exception exception);
    void RecordToolCall(string agentName, string toolName);
}

/// <summary>
/// Basic telemetry implementation.
/// </summary>
public class BasicTelemetry : ITelemetry
{
    private readonly ILogger _logger;

    public BasicTelemetry(ILogger<BasicTelemetry> logger)
    {
        _logger = logger;
    }

    public void RecordSuccess(string agentName, TimeSpan duration)
    {
        _logger.LogInformation("Agent {Agent} succeeded in {Duration}ms", agentName, duration.TotalMilliseconds);
    }

    public void RecordFailure(string agentName, Exception exception)
    {
        _logger.LogError(exception, "Agent {Agent} failed", agentName);
    }

    public void RecordToolCall(string agentName, string toolName)
    {
        _logger.LogDebug("Agent {Agent} called tool {Tool}", agentName, toolName);
    }
}
