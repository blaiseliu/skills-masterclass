using System.ComponentModel.DataAnnotations;
using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace RealEstateAgents.Core.Models;

/// <summary>
/// Represents a real estate property for investment analysis.
/// </summary>
public class Property
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [JsonPropertyName("address")]
    public required string Address { get; init; }

    [JsonPropertyName("price")]
    [Range(0, double.MaxValue)]
    public decimal Price { get; set; }

    [JsonPropertyName("monthly_rent")]
    [Range(0, double.MaxValue)]
    public decimal MonthlyRent { get; set; }

    [JsonPropertyName("annual_taxes")]
    [Range(0, double.MaxValue)]
    public decimal AnnualTaxes { get; set; }

    [JsonPropertyName("annual_insurance")]
    [Range(0, double.MaxValue)]
    public decimal AnnualInsurance { get; set; } = 1800;

    [JsonPropertyName("monthly_hoa")]
    [Range(0, double.MaxValue)]
    public decimal MonthlyHoa { get; set; }

    [JsonPropertyName("bedrooms")]
    [Range(0, 20)]
    public int Bedrooms { get; set; }

    [JsonPropertyName("bathrooms")]
    [Range(0, 20)]
    public int Bathrooms { get; set; }

    [JsonPropertyName("square_feet")]
    [Range(0, int.MaxValue)]
    public int? SquareFeet { get; set; }

    [JsonPropertyName("year_built")]
    [Range(1800, 2100)]
    public int YearBuilt { get; set; }

    [JsonPropertyName("property_type")]
    public PropertyType PropertyType { get; set; } = PropertyType.SingleFamily;

    [JsonPropertyName("city")]
    public string? City { get; set; }

    [JsonPropertyName("state")]
    public string? State { get; set; }

    [JsonPropertyName("zip_code")]
    public string? ZipCode { get; set; }

    [JsonPropertyName("neighborhood")]
    public string? Neighborhood { get; set; }

    [JsonPropertyName("listing_url")]
    public string? ListingUrl { get; set; }

    [JsonPropertyName("days_on_market")]
    public int? DaysOnMarket { get; set; }

    /// <summary>
    /// Checks if the property has all critical data for analysis.
    /// </summary>
    public bool HasCriticalData()
    {
        return !string.IsNullOrEmpty(Address) &&
               Price > 0 &&
               MonthlyRent > 0 &&
               AnnualTaxes > 0 &&
               Bedrooms > 0 &&
               YearBuilt > 0;
    }

    /// <summary>
    /// Gets a list of missing critical fields.
    /// </summary>
    public List<string> GetMissingFields()
    {
        var missing = new List<string>();

        if (string.IsNullOrEmpty(Address)) missing.Add("address");
        if (Price <= 0) missing.Add("price");
        if (MonthlyRent <= 0) missing.Add("monthly_rent");
        if (AnnualTaxes <= 0) missing.Add("annual_taxes");
        if (Bedrooms <= 0) missing.Add("bedrooms");
        if (YearBuilt <= 0) missing.Add("year_built");

        return missing;
    }

    /// <summary>
    /// Creates text suitable for embedding in vector search.
    /// </summary>
    public string ToEmbeddingText()
    {
        return $"{Address} {Bedrooms} bed {Bathrooms} bath {SquareFeet} sqft Built {YearBuilt} Price ${Price} Neighborhood {Neighborhood}";
    }
}

public enum PropertyType
{
    [EnumMember(Value = "single_family")]
    SingleFamily,
    [EnumMember(Value = "townhouse")]
    Townhouse,
    [EnumMember(Value = "condo")]
    Condo,
    [EnumMember(Value = "multi_family")]
    MultiFamily
}
