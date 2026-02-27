using System.ComponentModel;
using Microsoft.SemanticKernel;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Tools;

/// <summary>
/// Tools for retrieving market data and statistics.
/// </summary>
public class MarketDataTool
{
    private readonly IMarketDataService _marketService;

    public MarketDataTool(IMarketDataService marketService)
    {
        _marketService = marketService;
    }

    [KernelFunction, Description("Get market statistics for a city or ZIP code")]
    public async Task<MarketStatistics> GetMarketStats(
        [Description("City name or ZIP code")] string location)
    {
        return await _marketService.GetMarketStatisticsAsync(location);
    }

    [KernelFunction, Description("Get rent trends for an area")]
    public async Task<RentTrendResult> GetRentTrends(
        [Description("City or ZIP code")] string location,
        [Description("Number of months of history (default 24)")] int months = 24)
    {
        return await _marketService.GetRentTrendsAsync(location, months);
    }

    [KernelFunction, Description("Compare multiple markets")]
    public async Task<MarketComparisonResult> CompareMarkets(
        [Description("List of cities or ZIP codes to compare")] string[] locations)
    {
        var stats = new List<MarketStatistics>();
        foreach (var location in locations)
        {
            stats.Add(await _marketService.GetMarketStatisticsAsync(location));
        }

        return new MarketComparisonResult
        {
            Markets = stats.Select((s, i) => new MarketComparisonItem
            {
                Location = locations[i],
                MedianPrice = s.MedianPrice,
                AverageCapRate = s.AverageCapRate,
                PriceTrend = s.PriceTrend,
                PopulationGrowth = s.PopulationGrowth,
                Score = CalculateMarketScore(s)
            }).OrderByDescending(m => m.Score).ToList()
        };
    }

    [KernelFunction, Description("Get economic indicators for an area")]
    public async Task<EconomicIndicators> GetEconomicIndicators(
        [Description("City or metropolitan area")] string location)
    {
        return await _marketService.GetEconomicIndicatorsAsync(location);
    }

    private decimal CalculateMarketScore(MarketStatistics stats)
    {
        var score = 50m;

        // Population growth bonus
        if (stats.PopulationGrowth > 0.03m) score += 15;
        else if (stats.PopulationGrowth > 0.02m) score += 10;
        else if (stats.PopulationGrowth > 0.01m) score += 5;

        // Job growth bonus
        if (stats.JobGrowth > 0.03m) score += 15;
        else if (stats.JobGrowth > 0.02m) score += 10;
        else if (stats.JobGrowth > 0.01m) score += 5;

        // CAP rate bonus
        if (stats.AverageCapRate > 0.07m) score += 10;
        else if (stats.AverageCapRate > 0.06m) score += 5;

        // Price trend bonus
        if (stats.PriceTrend > 0.05m) score += 10;
        else if (stats.PriceTrend > 0.02m) score += 5;

        return score;
    }
}

public interface IMarketDataService
{
    Task<MarketStatistics> GetMarketStatisticsAsync(string location);
    Task<RentTrendResult> GetRentTrendsAsync(string location, int months);
    Task<EconomicIndicators> GetEconomicIndicatorsAsync(string location);
}

public class RentTrendResult
{
    public string Location { get; set; } = "";
    public List<RentDataPoint> DataPoints { get; set; } = new();
    public decimal CurrentMedian { get; set; }
    public decimal YearOverYearChange { get; set; }
    public decimal ProjectedNextYear { get; set; }
}

public class RentDataPoint
{
    public DateTime Date { get; set; }
    public decimal MedianRent { get; set; }
}

public class MarketComparisonResult
{
    public List<MarketComparisonItem> Markets { get; set; } = new();
}

public class MarketComparisonItem
{
    public string Location { get; set; } = "";
    public decimal MedianPrice { get; set; }
    public decimal AverageCapRate { get; set; }
    public decimal PriceTrend { get; set; }
    public decimal PopulationGrowth { get; set; }
    public decimal Score { get; set; }
}

public class EconomicIndicators
{
    public string Location { get; set; } = "";
    public decimal UnemploymentRate { get; set; }
    public decimal JobGrowthRate { get; set; }
    public decimal MedianIncome { get; set; }
    public decimal IncomeGrowth { get; set; }
    public int MajorEmployers { get; set; }
    public decimal GdpGrowth { get; set; }
}
