using System.Text.Json.Serialization;

namespace RealEstateAgents.Core.Models;

/// <summary>
/// Shared state for a deal being analyzed by multiple agents.
/// </summary>
public class DealContext
{
    [JsonPropertyName("deal_id")]
    public Guid DealId { get; init; } = Guid.NewGuid();

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    [JsonPropertyName("property")]
    public Property Property { get; set; } = null!;

    [JsonPropertyName("scout_result")]
    public ScoutResult? ScoutResult { get; set; }

    [JsonPropertyName("financial_result")]
    public FinancialAnalysis? FinancialResult { get; set; }

    [JsonPropertyName("due_diligence_result")]
    public DueDiligenceResult? DueDiligenceResult { get; set; }

    [JsonPropertyName("compliance_result")]
    public ComplianceResult? ComplianceResult { get; set; }

    [JsonPropertyName("status")]
    public DealStatus Status { get; set; } = DealStatus.Initialized;

    [JsonPropertyName("completed_agents")]
    public List<string> CompletedAgents { get; } = new();

    [JsonPropertyName("pending_agents")]
    public List<string> PendingAgents { get; } = new();

    [JsonPropertyName("audit_log")]
    public List<AuditEntry> AuditLog { get; } = new();

    [JsonPropertyName("requires_human_approval")]
    public bool RequiresHumanApproval { get; set; }

    [JsonPropertyName("approved_offer_amount")]
    public decimal? ApprovedOfferAmount { get; set; }

    [JsonPropertyName("rejection_reason")]
    public string? RejectionReason { get; set; }

    private readonly object _lock = new();

    public void Log(string agent, string action)
    {
        lock (_lock)
        {
            AuditLog.Add(new AuditEntry
            {
                Timestamp = DateTimeOffset.UtcNow,
                Agent = agent,
                Action = action
            });
        }
    }

    public void MarkComplete(string agentName)
    {
        lock (_lock)
        {
            PendingAgents.Remove(agentName);
            if (!CompletedAgents.Contains(agentName))
            {
                CompletedAgents.Add(agentName);
            }
            Log(agentName, "Task completed");
        }
    }

    public bool HasAgentConflict()
    {
        var recommendations = new[]
        {
            FinancialResult?.Recommendation,
            DueDiligenceResult?.Recommendation,
            ComplianceResult?.Recommendation
        }.Where(r => r.HasValue).Select(r => r!.Value).ToList();

        return recommendations.Distinct().Count() > 1;
    }

    public decimal GetAverageConfidence()
    {
        var confidences = new[]
        {
            ScoutResult?.Confidence,
            FinancialResult?.Confidence,
            DueDiligenceResult?.Confidence,
            ComplianceResult?.Confidence
        }.Where(c => c.HasValue).Select(c => c!.Value).ToList();

        return confidences.Any() ? confidences.Average() : 0;
    }

    public List<string> GetAllConditions()
    {
        var conditions = new List<string>();
        conditions.AddRange(FinancialResult?.Conditions ?? new List<string>());
        conditions.AddRange(DueDiligenceResult?.Conditions ?? new List<string>());
        conditions.AddRange(ComplianceResult?.Conditions ?? new List<string>());
        return conditions;
    }
}

public enum DealStatus
{
    Initialized,
    ScoutInProgress,
    ScoutComplete,
    FinancialAnalysisInProgress,
    FinancialAnalysisComplete,
    DueDiligenceInProgress,
    DueDiligenceComplete,
    ComplianceReviewInProgress,
    PendingHumanApproval,
    Approved,
    Rejected
}

public class AuditEntry
{
    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; set; }

    [JsonPropertyName("agent")]
    public string Agent { get; set; } = "";

    [JsonPropertyName("action")]
    public string Action { get; set; } = "";
}
