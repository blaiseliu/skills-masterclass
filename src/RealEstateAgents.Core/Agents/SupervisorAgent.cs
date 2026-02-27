using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using RealEstateAgents.Core.Communication;
using RealEstateAgents.Core.Models;
using RealEstateAgents.Core.Orchestration;

namespace RealEstateAgents.Core.Agents;

/// <summary>
/// Supervisor agent that coordinates the deal analysis pipeline.
/// </summary>
public class SupervisorAgent : BaseRealEstateAgent
{
    private readonly AgentTeam _team;
    private readonly WorkflowEngine _workflowEngine;

    public override string Name => "Supervisor";
    public override string Role => "Deal Flow Manager";

    public override string SystemPrompt => """
        You are the Deal Flow Manager for a real estate investment team.
        Your responsibilities include:

        - Receiving and validating analysis requests
        - Coordinating specialist agents (Scout, Financial, Due Diligence, Compliance)
        - Resolving conflicts between agent recommendations
        - Escalating to human review when necessary
        - Compiling final analysis reports

        Decision Framework:
        - If any agent returns FAIL with high confidence -> FAIL the deal
        - If agents disagree -> Evaluate severity and either escalate or conditionally pass
        - If all agents pass -> Compile final recommendation

        Escalation Triggers:
        - Deal value > $250,000
        - Multiple agent conflicts
        - Low confidence (< 60%)
        - Any compliance issues

        Always provide clear reasoning for decisions.
        """;

    public SupervisorAgent(
        Kernel kernel,
        ILogger<SupervisorAgent> logger,
        ITelemetry telemetry,
        AgentTeam team,
        WorkflowEngine workflowEngine)
        : base(kernel, logger, telemetry)
    {
        _team = team;
        _workflowEngine = workflowEngine;
    }

    public override async Task<AgentResponse> ProcessAsync(
        AgentMessage message,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var property = message.GetData<Property>();

        if (property == null)
        {
            return AgentResponse.FailureResponse(Name, "No property data in message");
        }

        try
        {
            Logger.LogInformation("Supervisor starting analysis for {Address}", property.Address);

            // Validate property data
            if (!property.HasCriticalData())
            {
                var missing = property.GetMissingFields();
                return AgentResponse.FailureResponse(
                    Name,
                    $"Missing critical data: {string.Join(", ", missing)}");
            }

            // Execute the analysis pipeline
            var result = await _workflowEngine.ExecutePipelineAsync(
                property,
                cancellationToken: cancellationToken);

            stopwatch.Stop();

            // Log completion
            Logger.LogInformation(
                "Supervisor completed analysis for {Address}: {Recommendation}",
                property.Address, result.Recommendation);

            return AgentResponse.SuccessResponse(
                Name,
                result,
                result.ConfidenceScore,
                stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Supervisor failed for {Address}", property?.Address);
            return AgentResponse.FailureResponse(Name, ex.Message);
        }
    }

    /// <summary>
    /// Analyze a property and return the complete result.
    /// </summary>
    public async Task<PropertyAnalysisResult> AnalyzePropertyAsync(
        Property property,
        InvestmentCriteria? criteria = null,
        CancellationToken cancellationToken = default)
    {
        var message = AgentMessage.ForDeal(Guid.NewGuid(), property);

        if (criteria != null)
        {
            message.WithData("criteria", criteria);
        }

        var response = await ProcessAsync(message, cancellationToken);

        if (response.Success && response.Output is PropertyAnalysisResult result)
        {
            return result;
        }

        return new PropertyAnalysisResult
        {
            PropertyId = property.Id,
            Address = property.Address,
            Recommendation = RecommendationType.InsufficientData,
            ConfidenceScore = 0
        };
    }

    /// <summary>
    /// Request human approval for a deal.
    /// </summary>
    public async Task<ApprovalRequest> CreateApprovalRequest(
        DealContext context,
        PropertyAnalysisResult result)
    {
        return new ApprovalRequest
        {
            DealId = context.DealId,
            Summary = GenerateSummary(context, result),
            Recommendation = result.Recommendation,
            MaxOffer = result.MaxOfferPrice,
            Risks = result.Risks,
            Urgency = CalculateUrgency(context),
            ReasonForEscalation = DetermineEscalationReason(context)
        };
    }

    private ApprovalSummary GenerateSummary(DealContext context, PropertyAnalysisResult result)
    {
        return new ApprovalSummary
        {
            Address = context.Property.Address,
            AskingPrice = context.Property.Price,
            MaxOffer = result.MaxOfferPrice,
            CapRate = result.Metrics?.CapRate,
            CashFlowMonthly = result.Metrics?.CashFlowMonthly,
            KeyRisks = result.Risks
                .Where(r => r.Severity >= SeverityLevel.High)
                .Select(r => r.Description)
                .ToList(),
            AgentVotes = new Dictionary<string, RecommendationType>
            {
                ["FinancialAnalyst"] = context.FinancialResult?.Recommendation ?? RecommendationType.InsufficientData,
                ["DueDiligence"] = context.DueDiligenceResult?.Recommendation ?? RecommendationType.InsufficientData,
                ["Compliance"] = context.ComplianceResult?.Recommendation ?? RecommendationType.InsufficientData
            }
        };
    }

    private ApprovalUrgency CalculateUrgency(DealContext context)
    {
        var daysOnMarket = context.Property.DaysOnMarket ?? 30;

        if (daysOnMarket < 7)
            return ApprovalUrgency.High;

        if (daysOnMarket < 21)
            return ApprovalUrgency.Medium;

        return ApprovalUrgency.Low;
    }

    private string DetermineEscalationReason(DealContext context)
    {
        var reasons = new List<string>();

        if (context.Property.Price > EscalationTriggers.AutoApprovalThreshold)
            reasons.Add("Price exceeds auto-approval threshold");

        if (context.HasAgentConflict())
            reasons.Add("Agent conflict detected");

        if (context.GetAverageConfidence() < EscalationTriggers.MinConfidenceForAutoApproval)
            reasons.Add("Low confidence score");

        if (context.DueDiligenceResult?.HasBlockingIssues == true)
            reasons.Add("Blocking issues in due diligence");

        return reasons.Any() ? string.Join("; ", reasons) : "Standard review";
    }
}

public class ApprovalRequest
{
    public Guid DealId { get; set; }
    public ApprovalSummary? Summary { get; set; }
    public RecommendationType Recommendation { get; set; }
    public decimal? MaxOffer { get; set; }
    public List<RiskFactor>? Risks { get; set; }
    public ApprovalUrgency Urgency { get; set; }
    public string ReasonForEscalation { get; set; } = "";
}

public class ApprovalSummary
{
    public string Address { get; set; } = "";
    public decimal AskingPrice { get; set; }
    public decimal? MaxOffer { get; set; }
    public decimal? CapRate { get; set; }
    public decimal? CashFlowMonthly { get; set; }
    public List<string> KeyRisks { get; set; } = new();
    public Dictionary<string, RecommendationType> AgentVotes { get; set; } = new();
}

public enum ApprovalUrgency
{
    Low,
    Medium,
    High
}
