using System.ComponentModel;
using Microsoft.SemanticKernel;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Tools;

/// <summary>
/// Tools for property search and MLS data retrieval.
/// </summary>
public class PropertySearchTool
{
    private readonly IPropertyService _propertyService;

    public PropertySearchTool(IPropertyService propertyService)
    {
        _propertyService = propertyService;
    }

    [KernelFunction, Description("Search MLS for properties matching investment criteria")]
    public async Task<List<PropertySummary>> SearchProperties(
        [Description("City, neighborhood, or ZIP code")] string location,
        [Description("Maximum purchase price in dollars")] decimal maxPrice,
        [Description("Minimum number of bedrooms")] int minBedrooms,
        [Description("Minimum square footage (optional)")] int? minSquareFeet = null,
        [Description("Maximum days on market (optional)")] int? maxDaysOnMarket = null)
    {
        var query = new PropertySearchQuery
        {
            Location = location,
            MaxPrice = maxPrice,
            MinBedrooms = minBedrooms,
            MinSquareFeet = minSquareFeet,
            MaxDaysOnMarket = maxDaysOnMarket
        };

        return await _propertyService.SearchAsync(query);
    }

    [KernelFunction, Description("Get detailed information for a specific property")]
    public async Task<Property?> GetPropertyDetails(
        [Description("Property ID or address")] string propertyId)
    {
        return await _propertyService.GetByIdAsync(propertyId);
    }
}

public interface IPropertyService
{
    Task<List<PropertySummary>> SearchAsync(PropertySearchQuery query);
    Task<Property?> GetByIdAsync(string propertyId);
}

public class PropertySearchQuery
{
    public string Location { get; set; } = "";
    public decimal MaxPrice { get; set; }
    public int MinBedrooms { get; set; }
    public int? MinSquareFeet { get; set; }
    public int? MaxDaysOnMarket { get; set; }
}

public class PropertySummary
{
    public string Id { get; set; } = "";
    public string Address { get; set; } = "";
    public decimal Price { get; set; }
    public decimal EstimatedRent { get; set; }
    public int Bedrooms { get; set; }
    public int Bathrooms { get; set; }
    public int SquareFeet { get; set; }
    public int YearBuilt { get; set; }
    public decimal AnnualTaxes { get; set; }
    public decimal AnnualInsurance { get; set; }
    public int DaysOnMarket { get; set; }
}
