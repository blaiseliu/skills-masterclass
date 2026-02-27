using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace RealEstateAgents.Compliance;

/// <summary>
/// Audit logger for compliance and debugging.
/// </summary>
public class AuditLogger
{
    private readonly ILogger _logger;
    private readonly IAuditStore _store;
    private readonly IPiiRedactor _redactor;

    public AuditLogger(
        ILogger<AuditLogger> logger,
        IAuditStore store,
        IPiiRedactor redactor)
    {
        _logger = logger;
        _store = store;
        _redactor = redactor;
    }

    /// <summary>
    /// Log an analysis request.
    /// </summary>
    public async Task LogAnalysisRequest(
        string userId,
        string propertyAddress,
        CancellationToken cancellationToken = default)
    {
        var entry = new AuditEntry
        {
            EventType = "AnalysisRequested",
            UserId = userId,
            ResourceId = _redactor.RedactAddress(propertyAddress),
            Timestamp = DateTimeOffset.UtcNow,
            Details = new Dictionary<string, object>
            {
                ["addressHash"] = HashAddress(propertyAddress)
            }
        };

        await LogAsync(entry, cancellationToken);
    }

    /// <summary>
    /// Log an agent decision.
    /// </summary>
    public async Task LogAgentDecision(
        string dealId,
        string agentName,
        object decision,
        CancellationToken cancellationToken = default)
    {
        var entry = new AuditEntry
        {
            EventType = "AgentDecision",
            ResourceId = dealId,
            Timestamp = DateTimeOffset.UtcNow,
            Details = new Dictionary<string, object>
            {
                ["agentName"] = agentName,
                ["decision"] = _redactor.RedactSensitive(decision)
            }
        };

        await LogAsync(entry, cancellationToken);
    }

    /// <summary>
    /// Log a human override.
    /// </summary>
    public async Task LogHumanOverride(
        string dealId,
        string userId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var entry = new AuditEntry
        {
            EventType = "HumanOverride",
            UserId = userId,
            ResourceId = dealId,
            Timestamp = DateTimeOffset.UtcNow,
            Details = new Dictionary<string, object>
            {
                ["reason"] = reason
            }
        };

        await LogAsync(entry, cancellationToken);
    }

    /// <summary>
    /// Log an offer submission.
    /// </summary>
    public async Task LogOfferSubmission(
        string dealId,
        decimal offerAmount,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var entry = new AuditEntry
        {
            EventType = "OfferSubmitted",
            UserId = userId,
            ResourceId = dealId,
            Timestamp = DateTimeOffset.UtcNow,
            Details = new Dictionary<string, object>
            {
                ["offerAmount"] = offerAmount
            }
        };

        await LogAsync(entry, cancellationToken);
    }

    /// <summary>
    /// Log a compliance violation.
    /// </summary>
    public async Task LogComplianceViolation(
        string dealId,
        string violationType,
        string description,
        CancellationToken cancellationToken = default)
    {
        var entry = new AuditEntry
        {
            EventType = "ComplianceViolation",
            ResourceId = dealId,
            Timestamp = DateTimeOffset.UtcNow,
            Details = new Dictionary<string, object>
            {
                ["violationType"] = violationType,
                ["description"] = description
            }
        };

        _logger.LogWarning(
            "Compliance violation logged for deal {DealId}: {Type}",
            dealId, violationType);

        await LogAsync(entry, cancellationToken);
    }

    /// <summary>
    /// Get audit trail for a deal.
    /// </summary>
    public async Task<List<AuditEntry>> GetDealAuditTrail(
        string dealId,
        CancellationToken cancellationToken = default)
    {
        return await _store.GetByResourceIdAsync(dealId, cancellationToken);
    }

    private async Task LogAsync(AuditEntry entry, CancellationToken cancellationToken)
    {
        await _store.AppendAsync(entry, cancellationToken);
        _logger.LogDebug(
            "Audit log: {EventType} for {ResourceId}",
            entry.EventType, entry.ResourceId);
    }

    private string HashAddress(string address)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(address));
        return Convert.ToBase64String(bytes)[..16];
    }
}

public interface IAuditStore
{
    Task AppendAsync(AuditEntry entry, CancellationToken cancellationToken = default);
    Task<List<AuditEntry>> GetByResourceIdAsync(string resourceId, CancellationToken cancellationToken = default);
    Task<List<AuditEntry>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
}

public class AuditEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string EventType { get; init; } = "";
    public string? UserId { get; init; }
    public string ResourceId { get; init; } = "";
    public DateTimeOffset Timestamp { get; init; }
    public Dictionary<string, object> Details { get; init; } = new();
}
