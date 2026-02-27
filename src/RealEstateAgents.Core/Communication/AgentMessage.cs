using System.Text.Json.Serialization;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Core.Communication;

/// <summary>
/// Message passed between agents.
/// </summary>
public class AgentMessage
{
    [JsonPropertyName("message_id")]
    public Guid MessageId { get; init; } = Guid.NewGuid();

    [JsonPropertyName("deal_id")]
    public Guid DealId { get; init; }

    [JsonPropertyName("from_agent")]
    public string FromAgent { get; init; } = "";

    [JsonPropertyName("to_agent")]
    public string ToAgent { get; init; } = "";

    [JsonPropertyName("type")]
    public MessageType Type { get; init; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;

    private readonly Dictionary<string, object> _data = new();

    [JsonPropertyName("data")]
    public Dictionary<string, object> Data => _data;

    /// <summary>
    /// Get data of a specific type from the message.
    /// </summary>
    public T? GetData<T>(string? key = null) where T : class
    {
        var dataKey = key ?? typeof(T).Name.ToLowerInvariant();
        return _data.TryGetValue(dataKey, out var value) ? value as T : null;
    }

    /// <summary>
    /// Set data in the message.
    /// </summary>
    public AgentMessage WithData<T>(string key, T value) where T : class
    {
        _data[key] = value;
        return this;
    }

    /// <summary>
    /// Create a message for a specific deal.
    /// </summary>
    public static AgentMessage ForDeal(Guid dealId, Property property)
    {
        return new AgentMessage
        {
            DealId = dealId,
            Type = MessageType.TaskAssignment,
            ToAgent = "*"
        }.WithData("property", property);
    }

    /// <summary>
    /// Create a response message.
    /// </summary>
    public static AgentMessage Response(Guid dealId, string fromAgent, string toAgent, object output)
    {
        return new AgentMessage
        {
            DealId = dealId,
            FromAgent = fromAgent,
            ToAgent = toAgent,
            Type = MessageType.TaskCompletion
        }.WithData("output", output);
    }
}

public enum MessageType
{
    TaskAssignment,
    TaskCompletion,
    Query,
    Response,
    Escalation,
    ApprovalRequest,
    Broadcast
}
