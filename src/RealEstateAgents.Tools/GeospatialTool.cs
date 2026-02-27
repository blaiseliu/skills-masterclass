using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace RealEstateAgents.Tools;

/// <summary>
/// Tools for geospatial analysis of properties.
/// </summary>
public class GeospatialTool
{
    private readonly IGeospatialService _geoService;

    public GeospatialTool(IGeospatialService geoService)
    {
        _geoService = geoService;
    }

    [KernelFunction, Description("Check if property is in a flood zone")]
    public async Task<FloodZoneResult> CheckFloodZone(
        [Description("Property address")] string address)
    {
        return await _geoService.CheckFloodZoneAsync(address);
    }

    [KernelFunction, Description("Get neighborhood demographics and statistics")]
    public async Task<NeighborhoodStats> GetNeighborhoodStats(
        [Description("Property address or coordinates")] string location)
    {
        return await _geoService.GetNeighborhoodStatsAsync(location);
    }

    [KernelFunction, Description("Calculate distance between two addresses")]
    public async Task<DistanceResult> CalculateDistance(
        [Description("First address")] string address1,
        [Description("Second address")] string address2)
    {
        return await _geoService.CalculateDistanceAsync(address1, address2);
    }

    [KernelFunction, Description("Find nearby amenities and their distances")]
    public async Task<List<AmenityResult>> FindNearbyAmenities(
        [Description("Property address")] string address,
        [Description("Search radius in miles")] double radiusMiles = 1.0,
        [Description("Amenity types: 'school', 'grocery', 'transit', 'park'")] string[]? amenityTypes = null)
    {
        return await _geoService.FindNearbyAmenitiesAsync(address, radiusMiles, amenityTypes);
    }
}

public interface IGeospatialService
{
    Task<FloodZoneResult> CheckFloodZoneAsync(string address);
    Task<NeighborhoodStats> GetNeighborhoodStatsAsync(string location);
    Task<DistanceResult> CalculateDistanceAsync(string address1, string address2);
    Task<List<AmenityResult>> FindNearbyAmenitiesAsync(string address, double radiusMiles, string[]? amenityTypes);
}

public class FloodZoneResult
{
    public bool InFloodZone { get; set; }
    public string? ZoneType { get; set; }
    public decimal? BaseFloodElevation { get; set; }
    public decimal EstimatedInsuranceCost { get; set; }
}

public class NeighborhoodStats
{
    public string Neighborhood { get; set; } = "";
    public decimal MedianIncome { get; set; }
    public decimal PopulationGrowth { get; set; }
    public decimal CrimeIndex { get; set; }
    public decimal SchoolRating { get; set; }
    public int WalkScore { get; set; }
}

public class DistanceResult
{
    public double DistanceMiles { get; set; }
    public double DistanceKm { get; set; }
    public int EstimatedDriveMinutes { get; set; }
}

public class AmenityResult
{
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public double DistanceMiles { get; set; }
    public double? Rating { get; set; }
}
