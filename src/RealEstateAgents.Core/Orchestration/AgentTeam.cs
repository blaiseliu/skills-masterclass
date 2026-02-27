using Microsoft.Extensions.Logging;
using RealEstateAgents.Core.Agents;
using RealEstateAgents.Core.Communication;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Core.Orchestration;

/// <summary>
/// Manages a team of agents working on deals.
/// </summary>
public class AgentTeam
{
    private readonly Dictionary<string, BaseRealEstateAgent> _agents = new();
    private readonly MessageChannel _channel;
    private readonly ILogger _logger;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ITelemetry _telemetry;

    public AgentTeam(MessageChannel channel, ILogger<AgentTeam> logger, ILoggerFactory loggerFactory, ITelemetry telemetry)
    {
        _channel = channel;
        _logger = logger;
        _loggerFactory = loggerFactory;
        _telemetry = telemetry;
    }

    /// <summary>
    /// Register an agent with the team.
    /// </summary>
    public void RegisterAgent(BaseRealEstateAgent agent)
    {
        _agents[agent.Name] = agent;
        _logger.LogInformation("Registered agent: {Name} ({Role})", agent.Name, agent.Role);
    }

    /// <summary>
    /// Get an agent by name.
    /// </summary>
    public BaseRealEstateAgent? GetAgent(string name)
    {
        return _agents.TryGetValue(name, out var agent) ? agent : null;
    }

    /// <summary>
    /// Get all registered agents.
    /// </summary>
    public IEnumerable<BaseRealEstateAgent> GetAllAgents() => _agents.Values;

    /// <summary>
    /// Analyze a property using all registered agents.
    /// </summary>
    public async Task<PropertyAnalysisResult> AnalyzePropertyAsync(
        Property property,
        InvestmentCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        var dealId = Guid.NewGuid();
        var context = new DealContext
        {
            DealId = dealId,
            Property = property,
            Status = DealStatus.Initialized
        };

        var result = new PropertyAnalysisResult
        {
            PropertyId = property.Id,
            DealId = dealId,
            Address = property.Address
        };

        context.Log("AgentTeam", "Starting analysis");

        try
        {
            // Phase 1: Property Scout (parallel with Financial)
            if (_agents.TryGetValue("PropertyScout", out var scout))
            {
                context.Status = DealStatus.ScoutInProgress;
                var scoutMessage = AgentMessage.ForDeal(dealId, property);
                var scoutResponse = await scout.ProcessAsync(scoutMessage, cancellationToken);

                if (scoutResponse.Success && scoutResponse.Output is ScoutResult scoutResult)
                {
                    context.ScoutResult = scoutResult;
                    result.AgentResults["PropertyScout"] = new AgentResultSummary
                    {
                        AgentName = "PropertyScout",
                        Confidence = scoutResult.Confidence,
                        ExecutionTimeMs = scoutResponse.ExecutionTimeMs
                    };
                }

                context.MarkComplete("PropertyScout");
                context.Status = DealStatus.ScoutComplete;
            }

            // Phase 2: Financial Analysis (can run parallel with Scout)
            if (_agents.TryGetValue("FinancialAnalyst", out var financial))
            {
                context.Status = DealStatus.FinancialAnalysisInProgress;
                var financialMessage = AgentMessage.ForDeal(dealId, property)
                    .WithData("scoutResult", context.ScoutResult!);

                var financialResponse = await financial.ProcessAsync(financialMessage, cancellationToken);

                if (financialResponse.Success && financialResponse.Output is FinancialAnalysis financialResult)
                {
                    context.FinancialResult = financialResult;
                    result.Metrics = financialResult.Metrics;
                    result.MaxOfferPrice = financialResult.MaxOfferPrice;
                    result.Conditions.AddRange(financialResult.Conditions);
                    result.AgentResults["FinancialAnalyst"] = new AgentResultSummary
                    {
                        AgentName = "FinancialAnalyst",
                        Recommendation = financialResult.Recommendation,
                        Confidence = financialResult.Confidence,
                        ExecutionTimeMs = financialResponse.ExecutionTimeMs
                    };
                }

                context.MarkComplete("FinancialAnalyst");
                context.Status = DealStatus.FinancialAnalysisComplete;
            }

            // Phase 3: Due Diligence
            if (_agents.TryGetValue("DueDiligence", out var dueDiligence))
            {
                context.Status = DealStatus.DueDiligenceInProgress;
                var ddMessage = AgentMessage.ForDeal(dealId, property)
                    .WithData("scoutResult", context.ScoutResult!);

                var ddResponse = await dueDiligence.ProcessAsync(ddMessage, cancellationToken);

                if (ddResponse.Success && ddResponse.Output is DueDiligenceResult ddResult)
                {
                    context.DueDiligenceResult = ddResult;
                    result.Risks.AddRange(ddResult.Risks);
                    result.Conditions.AddRange(ddResult.Conditions);
                    result.AgentResults["DueDiligence"] = new AgentResultSummary
                    {
                        AgentName = "DueDiligence",
                        Recommendation = ddResult.Recommendation,
                        Confidence = ddResult.Confidence,
                        ExecutionTimeMs = ddResponse.ExecutionTimeMs
                    };
                }

                context.MarkComplete("DueDiligence");
                context.Status = DealStatus.DueDiligenceComplete;
            }

            // Phase 4: Compliance Review
            if (_agents.TryGetValue("Compliance", out var compliance))
            {
                context.Status = DealStatus.ComplianceReviewInProgress;
                var complianceMessage = AgentMessage.ForDeal(dealId, property)
                    .WithData("financialResult", context.FinancialResult!);

                var complianceResponse = await compliance.ProcessAsync(complianceMessage, cancellationToken);

                if (complianceResponse.Success && complianceResponse.Output is ComplianceResult complianceResult)
                {
                    context.ComplianceResult = complianceResult;
                    result.ComplianceIssues.AddRange(complianceResult.Issues.Select(i => i.Description));
                    result.Conditions.AddRange(complianceResult.Conditions);
                    result.AgentResults["Compliance"] = new AgentResultSummary
                    {
                        AgentName = "Compliance",
                        Recommendation = complianceResult.Recommendation,
                        Confidence = complianceResult.Confidence,
                        ExecutionTimeMs = complianceResponse.ExecutionTimeMs
                    };
                }

                context.MarkComplete("Compliance");
            }

            // Resolve final recommendation
            var resolver = new ConflictResolver(_loggerFactory.CreateLogger<ConflictResolver>());
            var resolution = await resolver.Resolve(context);

            result.Recommendation = resolution.Recommendation;
            result.ConfidenceScore = context.GetAverageConfidence();

            // Check if human approval needed
            if (resolution.RequiresEscalation || EscalationTriggers.RequiresHumanReview(context))
            {
                result.RequiresHumanApproval = true;
                result.RequiresHumanReview = true;
                context.Status = DealStatus.PendingHumanApproval;
            }
            else
            {
                context.Status = DealStatus.Approved;
            }

            context.Log("AgentTeam", $"Analysis complete: {result.Recommendation}");

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Analysis failed for deal {DealId}", dealId);
            result.Recommendation = RecommendationType.InsufficientData;
            result.ConfidenceScore = 0;
            return result;
        }
    }
}
