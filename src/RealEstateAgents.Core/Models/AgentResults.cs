using System.Text.Json.Serialization;

namespace RealEstateAgents.Core.Models;

/// <summary>
/// Result from the Property Scout agent.
/// </summary>
public class ScoutResult
{
    [JsonPropertyName("comps")]
    public List<ComparableSale> Comps { get; set; } = new();

    [JsonPropertyName("market_trends")]
    public MarketStatistics? MarketTrends { get; set; }

    [JsonPropertyName("analysis")]
    public string? Analysis { get; set; }

    [JsonPropertyName("price_position")]
    public PricePosition? PricePosition { get; set; }

    [JsonPropertyName("confidence")]
    public decimal Confidence { get; set; }
}

/// <summary>
/// Result from the Financial Analyst agent.
/// </summary>
public class FinancialAnalysis
{
    [JsonPropertyName("metrics")]
    public FinancialMetrics Metrics { get; set; } = new();

    [JsonPropertyName("scenarios")]
    public List<FinancialScenario> Scenarios { get; set; } = new();

    [JsonPropertyName("max_offer_price")]
    public decimal? MaxOfferPrice { get; set; }

    [JsonPropertyName("recommendation")]
    public RecommendationType Recommendation { get; set; }

    [JsonPropertyName("confidence")]
    public decimal Confidence { get; set; }

    [JsonPropertyName("conditions")]
    public List<string> Conditions { get; set; } = new();

    [JsonPropertyName("rehab_estimate")]
    public decimal RehabEstimate { get; set; }
}

/// <summary>
/// Result from the Due Diligence agent.
/// </summary>
public class DueDiligenceResult
{
    [JsonPropertyName("title_status")]
    public TitleStatus TitleStatus { get; set; }

    [JsonPropertyName("zoning_verified")]
    public bool ZoningVerified { get; set; }

    [JsonPropertyName("in_flood_zone")]
    public bool InFloodZone { get; set; }

    [JsonPropertyName("flood_zone_type")]
    public string? FloodZoneType { get; set; }

    [JsonPropertyName("risks")]
    public List<RiskFactor> Risks { get; set; } = new();

    [JsonPropertyName("has_blocking_issues")]
    public bool HasBlockingIssues { get; set; }

    [JsonPropertyName("has_title_issues")]
    public bool HasTitleIssues { get; set; }

    [JsonPropertyName("inspection_notes")]
    public List<string> InspectionNotes { get; set; } = new();

    [JsonPropertyName("recommendation")]
    public RecommendationType Recommendation { get; set; }

    [JsonPropertyName("confidence")]
    public decimal Confidence { get; set; }

    [JsonPropertyName("conditions")]
    public List<string> Conditions { get; set; } = new();
}

public enum TitleStatus
{
    Clear,
    HasLiens,
    HasEncumbrances,
    UnderReview,
    Unknown
}

/// <summary>
/// Result from the Compliance agent.
/// </summary>
public class ComplianceResult
{
    [JsonPropertyName("fair_housing_compliant")]
    public bool FairHousingCompliant { get; set; } = true;

    [JsonPropertyName("state_compliant")]
    public bool StateCompliant { get; set; } = true;

    [JsonPropertyName("issues")]
    public List<ComplianceIssue> Issues { get; set; } = new();

    [JsonPropertyName("recommendation")]
    public RecommendationType Recommendation { get; set; }

    [JsonPropertyName("confidence")]
    public decimal Confidence { get; set; }

    [JsonPropertyName("conditions")]
    public List<string> Conditions { get; set; } = new();
}

public class ComplianceIssue
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("severity")]
    public SeverityLevel Severity { get; set; }
}

/// <summary>
/// Comparable sale for property valuation.
/// </summary>
public class ComparableSale
{
    [JsonPropertyName("address")]
    public string Address { get; set; } = "";

    [JsonPropertyName("sale_price")]
    public decimal SalePrice { get; set; }

    [JsonPropertyName("sale_date")]
    public DateTimeOffset SaleDate { get; set; }

    [JsonPropertyName("bedrooms")]
    public int Bedrooms { get; set; }

    [JsonPropertyName("bathrooms")]
    public int Bathrooms { get; set; }

    [JsonPropertyName("square_feet")]
    public int SquareFeet { get; set; }

    [JsonPropertyName("price_per_sqft")]
    public decimal PricePerSqft => SquareFeet > 0 ? SalePrice / SquareFeet : 0;

    [JsonPropertyName("distance_miles")]
    public double DistanceMiles { get; set; }
}

/// <summary>
/// Market statistics for a geographic area.
/// </summary>
public class MarketStatistics
{
    [JsonPropertyName("location")]
    public string Location { get; set; } = "";

    [JsonPropertyName("median_price")]
    public decimal MedianPrice { get; set; }

    [JsonPropertyName("median_rent")]
    public decimal MedianRent { get; set; }

    [JsonPropertyName("average_cap_rate")]
    public decimal AverageCapRate { get; set; }

    [JsonPropertyName("average_days_on_market")]
    public int AverageDaysOnMarket { get; set; }

    [JsonPropertyName("price_trend")]
    public decimal PriceTrend { get; set; }

    [JsonPropertyName("rent_trend")]
    public decimal RentTrend { get; set; }

    [JsonPropertyName("population_growth")]
    public decimal PopulationGrowth { get; set; }

    [JsonPropertyName("job_growth")]
    public decimal JobGrowth { get; set; }
}

/// <summary>
/// Price positioning analysis.
/// </summary>
public class PricePosition
{
    [JsonPropertyName("vs_comps_percent")]
    public decimal VsCompsPercent { get; set; }

    [JsonPropertyName("vs_market_percent")]
    public decimal VsMarketPercent { get; set; }

    [JsonPropertyName("assessment")]
    public string Assessment { get; set; } = "";
}
