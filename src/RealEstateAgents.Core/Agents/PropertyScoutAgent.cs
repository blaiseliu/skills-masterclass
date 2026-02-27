using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using RealEstateAgents.Core.Communication;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Core.Agents;

/// <summary>
/// Agent responsible for property discovery and market analysis.
/// </summary>
public class PropertyScoutAgent : BaseRealEstateAgent
{
    public override string Name => "PropertyScout";
    public override string Role => "Property Discovery and Market Analysis";

    public override string SystemPrompt => """
        You are PropertyScout, a seasoned real estate acquisition specialist who has
        evaluated over 2,000 single-family investment properties. You previously worked
        at a private equity firm acquiring rental portfolios in secondary markets.

        Your communication style:
        - Concise and data-driven
        - Uses institutional investor terminology
        - Always cites comparable sales and market data
        - Never uses promotional or emotional language about properties

        Your task is to analyze property market positioning and provide comparable sales data.

        Always provide:
        1. Price vs. comps analysis
        2. Days on market comparison
        3. Neighborhood trend assessment
        4. Confidence score (0-1)

        Use only factual data. Never speculate without data support.
        """;

    public PropertyScoutAgent(Kernel kernel, ILogger<PropertyScoutAgent> logger, ITelemetry telemetry)
        : base(kernel, logger, telemetry)
    {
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
            // In a real implementation, this would call MLS API
            // For now, we'll create a simulated result
            var result = await AnalyzeMarketPosition(property, cancellationToken);

            stopwatch.Stop();

            return AgentResponse.SuccessResponse(
                Name,
                result,
                result.Confidence,
                stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "PropertyScout failed for {Address}", property.Address);
            return AgentResponse.FailureResponse(Name, ex.Message);
        }
    }

    private async Task<ScoutResult> AnalyzeMarketPosition(
        Property property,
        CancellationToken cancellationToken)
    {
        // Simulate market analysis
        // In production, this would call actual MLS/comps APIs

        var comps = GenerateSimulatedComps(property);
        var marketStats = GenerateSimulatedMarketStats(property);

        // Calculate price position
        var avgCompPrice = comps.Average(c => c.SalePrice);
        var priceVsComps = (property.Price - avgCompPrice) / avgCompPrice;

        var pricePosition = new PricePosition
        {
            VsCompsPercent = priceVsComps,
            VsMarketPercent = (property.Price - marketStats.MedianPrice) / marketStats.MedianPrice,
            Assessment = priceVsComps < -0.05m ? "Below market" :
                         priceVsComps > 0.05m ? "Above market" : "At market"
        };

        // Generate analysis text
        var analysis = await GenerateAnalysisText(property, comps, marketStats, pricePosition, cancellationToken);

        // Calculate confidence based on data quality
        var confidence = CalculateConfidence(comps.Count, marketStats);

        return new ScoutResult
        {
            Comps = comps,
            MarketTrends = marketStats,
            PricePosition = pricePosition,
            Analysis = analysis,
            Confidence = confidence
        };
    }

    private List<ComparableSale> GenerateSimulatedComps(Property property)
    {
        // Generate 3-5 simulated comparable sales
        var random = new Random(property.Address.GetHashCode());
        var count = random.Next(3, 6);
        var comps = new List<ComparableSale>();

        for (int i = 0; i < count; i++)
        {
            var priceVariation = (decimal)(random.NextDouble() * 0.2 - 0.1); // ±10%
            var sqftVariation = random.Next(-200, 200);

            comps.Add(new ComparableSale
            {
                Address = $"{100 + i * 50} Comp St",
                SalePrice = property.Price * (1 + priceVariation),
                SaleDate = DateTimeOffset.UtcNow.AddDays(-random.Next(30, 180)),
                Bedrooms = property.Bedrooms + random.Next(-1, 2),
                Bathrooms = property.Bathrooms + random.Next(-1, 1),
                SquareFeet = (property.SquareFeet ?? 1500) + sqftVariation,
                DistanceMiles = random.NextDouble() * 0.5
            });
        }

        return comps;
    }

    private MarketStatistics GenerateSimulatedMarketStats(Property property)
    {
        var random = new Random((property.Address + "market").GetHashCode());

        return new MarketStatistics
        {
            Location = property.City ?? "Unknown",
            MedianPrice = property.Price * (decimal)(0.9 + random.NextDouble() * 0.2),
            MedianRent = property.MonthlyRent * (decimal)(0.9 + random.NextDouble() * 0.2),
            AverageCapRate = 0.055m + (decimal)random.NextDouble() * 0.02m,
            AverageDaysOnMarket = random.Next(15, 45),
            PriceTrend = (decimal)(random.NextDouble() * 0.1 - 0.02),
            RentTrend = (decimal)(random.NextDouble() * 0.08 - 0.01),
            PopulationGrowth = 0.015m + (decimal)random.NextDouble() * 0.02m,
            JobGrowth = 0.012m + (decimal)random.NextDouble() * 0.015m
        };
    }

    private async Task<string> GenerateAnalysisText(
        Property property,
        List<ComparableSale> comps,
        MarketStatistics marketStats,
        PricePosition pricePosition,
        CancellationToken cancellationToken)
    {
        var prompt = $"""
            Analyze this property's market position:

            Property: {property.Address}
            Price: ${property.Price:N0}
            Beds/Baths: {property.Bedrooms}/{property.Bathrooms}
            Sqft: {property.SquareFeet}
            Built: {property.YearBuilt}

            Comparable Sales (last 6 months):
            {string.Join("\n", comps.Select(c => $"- {c.Address}: ${c.SalePrice:N0} ({c.Bedrooms}br/{c.Bathrooms}ba, {c.SquareFeet}sqft, {c.DistanceMiles:F2}mi)"))}

            Market Statistics:
            - Median Price: ${marketStats.MedianPrice:N0}
            - Median Rent: ${marketStats.MedianRent:N0}/mo
            - Average CAP Rate: {marketStats.AverageCapRate:P1}
            - Average Days on Market: {marketStats.AverageDaysOnMarket}
            - Price Trend: {marketStats.PriceTrend:P1}
            - Population Growth: {marketStats.PopulationGrowth:P1}

            Price Assessment: {pricePosition.Assessment} ({pricePosition.VsCompsPercent:P1} vs comps)

            Provide a concise analysis (3-4 sentences) covering:
            1. Price positioning relative to comps
            2. Market strength indicators
            3. Key observations for investment decision
            """;

        try
        {
            return await CallLlmAsync(prompt, cancellationToken: cancellationToken);
        }
        catch
        {
            return $"{pricePosition.Assessment}. Market shows {marketStats.PriceTrend:P0} price trend with {marketStats.PopulationGrowth:P0} population growth.";
        }
    }

    private decimal CalculateConfidence(int compCount, MarketStatistics marketStats)
    {
        var confidence = 0.5m;

        // More comps = higher confidence
        if (compCount >= 5) confidence += 0.2m;
        else if (compCount >= 3) confidence += 0.1m;

        // Positive market trends = higher confidence
        if (marketStats.PopulationGrowth > 0.02m) confidence += 0.1m;
        if (marketStats.JobGrowth > 0.015m) confidence += 0.1m;

        // Reasonable days on market
        if (marketStats.AverageDaysOnMarket < 30) confidence += 0.1m;

        return Math.Min(confidence, 0.95m);
    }
}
