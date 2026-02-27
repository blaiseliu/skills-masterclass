using Microsoft.Extensions.Logging;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Memory;

/// <summary>
/// Store for deal history and learned patterns.
/// </summary>
public class DealHistoryStore
{
    private readonly IVectorDatabase _vectorDb;
    private readonly IEmbeddingClient _embeddingClient;
    private readonly IDealRecordStore _recordStore;
    private readonly ILogger _logger;

    public DealHistoryStore(
        IVectorDatabase vectorDb,
        IEmbeddingClient embeddingClient,
        IDealRecordStore recordStore,
        ILogger<DealHistoryStore> logger)
    {
        _vectorDb = vectorDb;
        _embeddingClient = embeddingClient;
        _recordStore = recordStore;
        _logger = logger;
    }

    /// <summary>
    /// Get relevant deal history for a new deal.
    /// </summary>
    public async Task<DealHistory> GetRelevantHistory(
        Property newDeal,
        CancellationToken cancellationToken = default)
    {
        var embeddingText = newDeal.ToEmbeddingText();
        var embedding = await _embeddingClient.EmbedAsync(embeddingText, cancellationToken);

        var similarDeals = await _vectorDb.SearchAsync(
            collection: "deal_outcomes",
            embedding: embedding,
            k: 20,
            cancellationToken: cancellationToken);

        var dealRecords = similarDeals
            .Where(r => r.Document is DealRecord)
            .Select(r => (DealRecord)r.Document!)
            .ToList();

        return new DealHistory
        {
            SimilarDeals = dealRecords,
            AccuracyHistory = GetPredictionAccuracy(dealRecords),
            CommonPitfalls = IdentifyPitfalls(dealRecords),
            RecommendedAdjustments = GetAdjustments(dealRecords)
        };
    }

    /// <summary>
    /// Record the outcome of a deal.
    /// </summary>
    public async Task RecordOutcome(
        string dealId,
        DealOutcome outcome,
        CancellationToken cancellationToken = default)
    {
        var deal = await _recordStore.GetAsync(dealId);
        if (deal == null)
        {
            _logger.LogWarning("Deal {DealId} not found for outcome recording", dealId);
            return;
        }

        // Calculate prediction accuracy
        var accuracy = CalculateAccuracy(deal.Prediction, outcome);

        // Update deal record
        deal.Outcome = outcome;
        deal.PredictionAccuracy = accuracy;

        // Store in vector database for future retrieval
        var embedding = await _embeddingClient.EmbedAsync(
            deal.Property.ToEmbeddingText(),
            cancellationToken);

        await _vectorDb.UpsertAsync(
            collection: "deal_outcomes",
            id: dealId,
            embedding: embedding,
            document: deal,
            cancellationToken: cancellationToken);

        // Persist the record
        await _recordStore.SaveAsync(deal);

        _logger.LogInformation(
            "Recorded outcome for deal {DealId} with accuracy {Accuracy:P0}",
            dealId, accuracy);
    }

    private decimal CalculateAccuracy(DealPrediction pred, DealOutcome actual)
    {
        if (actual.ActualRent == 0 || actual.ActualExpenses == 0 || actual.ActualCashFlow == 0)
            return 0;

        var rentVariance = Math.Abs(pred.ExpectedRent - actual.ActualRent) / actual.ActualRent;
        var expenseVariance = Math.Abs(pred.ExpectedExpenses - actual.ActualExpenses) / actual.ActualExpenses;
        var cashFlowVariance = Math.Abs(pred.ExpectedCashFlow - actual.ActualCashFlow) / Math.Abs(actual.ActualCashFlow);

        return 1 - ((rentVariance + expenseVariance + cashFlowVariance) / 3);
    }

    private decimal GetPredictionAccuracy(List<DealRecord> deals)
    {
        var withOutcome = deals.Where(d => d.PredictionAccuracy > 0).ToList();
        if (!withOutcome.Any()) return 0;

        return withOutcome.Average(d => d.PredictionAccuracy);
    }

    private List<string> IdentifyPitfalls(List<DealRecord> deals)
    {
        var pitfalls = new List<string>();

        var underperforming = deals
            .Where(d => d.Outcome != null && d.Outcome.ActualCashFlow < d.Prediction.ExpectedCashFlow)
            .ToList();

        if (underperforming.Any(d => d.Outcome!.ActualExpenses > d.Prediction.ExpectedExpenses * 1.2m))
        {
            pitfalls.Add("Expenses often exceed estimates by 20%+");
        }

        if (underperforming.Any(d => d.Outcome!.ActualRent < d.Prediction.ExpectedRent * 0.9m))
        {
            pitfalls.Add("Rent often achieves less than 90% of projection");
        }

        return pitfalls;
    }

    private List<string> GetAdjustments(List<DealRecord> deals)
    {
        var adjustments = new List<string>();

        var avgAccuracy = GetPredictionAccuracy(deals);
        if (avgAccuracy < 0.85m)
        {
            adjustments.Add($"Historical accuracy is {avgAccuracy:P0} - consider wider margins");
        }

        return adjustments;
    }
}

public interface IDealRecordStore
{
    Task<DealRecord?> GetAsync(string dealId);
    Task SaveAsync(DealRecord record);
}

public class DealRecord
{
    public string DealId { get; set; } = "";
    public Property Property { get; set; } = null!;
    public DealPrediction Prediction { get; set; } = new();
    public DealOutcome? Outcome { get; set; }
    public decimal PredictionAccuracy { get; set; }
}

public class DealPrediction
{
    public decimal ExpectedRent { get; set; }
    public decimal ExpectedExpenses { get; set; }
    public decimal ExpectedCashFlow { get; set; }
}

public class DealOutcome
{
    public decimal ActualRent { get; set; }
    public decimal ActualExpenses { get; set; }
    public decimal ActualCashFlow { get; set; }
}

public class DealHistory
{
    public List<DealRecord> SimilarDeals { get; set; } = new();
    public decimal AccuracyHistory { get; set; }
    public List<string> CommonPitfalls { get; set; } = new();
    public List<string> RecommendedAdjustments { get; set; } = new();
}
