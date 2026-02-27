using System.ComponentModel;
using Microsoft.SemanticKernel;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Tools;

/// <summary>
/// Tools for comparable sales analysis.
/// </summary>
public class CompAnalysisTool
{
    private readonly ICompService _compService;

    public CompAnalysisTool(ICompService compService)
    {
        _compService = compService;
    }

    [KernelFunction, Description("Get comparable sales within radius of a property")]
    public async Task<List<ComparableSale>> GetComps(
        [Description("Full property address")] string address,
        [Description("Search radius in miles (default 0.5)")] double radiusMiles = 0.5,
        [Description("Months of history to search (default 6)")] int monthsHistory = 6,
        [Description("Maximum number of results (default 10)")] int maxResults = 10)
    {
        return await _compService.GetComparableSalesAsync(address, radiusMiles, monthsHistory, maxResults);
    }

    [KernelFunction, Description("Calculate price per square foot from comps")]
    public CompPriceAnalysis AnalyzeCompPrices(
        [Description("List of comparable sales")] List<ComparableSale> comps,
        [Description("Subject property square footage")] int subjectSqft)
    {
        if (!comps.Any())
        {
            return new CompPriceAnalysis
            {
                AveragePricePerSqft = 0,
                MedianPricePerSqft = 0,
                PredictedValue = 0,
                Confidence = 0
            };
        }

        var pricesPerSqft = comps
            .Where(c => c.SquareFeet > 0)
            .Select(c => c.PricePerSqft)
            .OrderBy(p => p)
            .ToList();

        var avg = pricesPerSqft.Average();
        var median = pricesPerSqft.Count % 2 == 0
            ? (pricesPerSqft[pricesPerSqft.Count / 2 - 1] + pricesPerSqft[pricesPerSqft.Count / 2]) / 2
            : pricesPerSqft[pricesPerSqft.Count / 2];

        // Calculate confidence based on comp count and price variance
        var variance = pricesPerSqft.Count > 1
            ? (decimal)pricesPerSqft.StandardDeviation() / avg
            : 0.5m;

        var confidence = Math.Max(0.3m, Math.Min(0.95m, 1 - (decimal)variance));

        return new CompPriceAnalysis
        {
            AveragePricePerSqft = avg,
            MedianPricePerSqft = median,
            PredictedValue = median * subjectSqft,
            Confidence = confidence
        };
    }
}

public interface ICompService
{
    Task<List<ComparableSale>> GetComparableSalesAsync(
        string address,
        double radiusMiles,
        int monthsHistory,
        int maxResults);
}

public class CompPriceAnalysis
{
    public decimal AveragePricePerSqft { get; set; }
    public decimal MedianPricePerSqft { get; set; }
    public decimal PredictedValue { get; set; }
    public decimal Confidence { get; set; }
}

internal static class EnumerableExtensions
{
    public static double StandardDeviation(this IEnumerable<decimal> values)
    {
        var list = values.ToList();
        var avg = (double)list.Average();
        var sum = list.Sum(d => Math.Pow((double)d - avg, 2));
        return Math.Sqrt(sum / list.Count);
    }
}
