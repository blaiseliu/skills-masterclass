using System.ComponentModel.DataAnnotations;
using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace RealEstateAgents.Core.Models;

/// <summary>
/// Complete property analysis result from all agents.
/// </summary>
public class PropertyAnalysisResult
{
    [JsonPropertyName("property_id")]
    [JsonPropertyOrder(0)]
    public required string PropertyId { get; init; }

    [JsonPropertyName("deal_id")]
    public Guid DealId { get; init; }

    [JsonPropertyName("address")]
    [JsonPropertyOrder(1)]
    public required string Address { get; init; }

    [JsonPropertyName("recommendation")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public RecommendationType Recommendation { get; set; }

    [JsonPropertyName("confidence_score")]
    [Range(0, 1)]
    public decimal ConfidenceScore { get; set; }

    [JsonPropertyName("metrics")]
    public FinancialMetrics? Metrics { get; set; }

    [JsonPropertyName("max_offer_price")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? MaxOfferPrice { get; set; }

    [JsonPropertyName("risks")]
    public List<RiskFactor> Risks { get; set; } = new();

    [JsonPropertyName("conditions")]
    public List<string> Conditions { get; set; } = new();

    [JsonPropertyName("key_factors")]
    public List<string> KeyFactors { get; set; } = new();

    [JsonPropertyName("flags")]
    public List<string> Flags { get; set; } = new();

    [JsonPropertyName("safety_flags")]
    public List<string> SafetyFlags { get; set; } = new();

    [JsonPropertyName("compliance_issues")]
    public List<string> ComplianceIssues { get; set; } = new();

    [JsonPropertyName("requires_human_approval")]
    public bool RequiresHumanApproval { get; set; }

    [JsonPropertyName("requires_human_review")]
    public bool RequiresHumanReview { get; set; }

    [JsonPropertyName("analysis_timestamp")]
    public DateTimeOffset AnalysisTimestamp { get; set; } = DateTimeOffset.UtcNow;

    [JsonPropertyName("agent_results")]
    public Dictionary<string, AgentResultSummary> AgentResults { get; set; } = new();
}

public enum RecommendationType
{
    [EnumMember(Value = "PASS")]
    Pass,
    [EnumMember(Value = "PASS_WITH_CONDITIONS")]
    PassWithConditions,
    [EnumMember(Value = "FAIL")]
    Fail,
    [EnumMember(Value = "INSUFFICIENT_DATA")]
    InsufficientData
}

public class RiskFactor
{
    [JsonPropertyName("category")]
    public RiskCategory Category { get; set; }

    [JsonPropertyName("description")]
    public required string Description { get; init; }

    [JsonPropertyName("severity")]
    public SeverityLevel Severity { get; set; }

    [JsonPropertyName("mitigation")]
    public string? Mitigation { get; set; }
}

public enum RiskCategory
{
    Location,
    Financial,
    Physical,
    Legal,
    Market
}

public enum SeverityLevel
{
    Low,
    Medium,
    High,
    Critical
}

public class AgentResultSummary
{
    [JsonPropertyName("agent_name")]
    public string AgentName { get; set; } = "";

    [JsonPropertyName("recommendation")]
    public RecommendationType? Recommendation { get; set; }

    [JsonPropertyName("confidence")]
    public decimal? Confidence { get; set; }

    [JsonPropertyName("execution_time_ms")]
    public long ExecutionTimeMs { get; set; }
}
