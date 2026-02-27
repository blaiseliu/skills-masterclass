using Microsoft.AspNetCore.Mvc;
using RealEstateAgents.Core.Agents;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Api.Controllers;

/// <summary>
/// Controller for deal analysis operations.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class DealsController : ControllerBase
{
    private readonly SupervisorAgent _supervisor;
    private readonly ILogger<DealsController> _logger;

    public DealsController(
        SupervisorAgent supervisor,
        ILogger<DealsController> logger)
    {
        _supervisor = supervisor;
        _logger = logger;
    }

    /// <summary>
    /// Analyze a property for investment potential.
    /// </summary>
    [HttpPost("analyze")]
    [ProducesResponseType(typeof(PropertyAnalysisResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PropertyAnalysisResult>> AnalyzeProperty(
        [FromBody] AnalyzeRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrEmpty(request.Address))
        {
            return BadRequest("Address is required");
        }

        _logger.LogInformation("Analysis requested for {Address}", request.Address);

        var property = new Property
        {
            Address = request.Address,
            Price = request.Price,
            MonthlyRent = request.MonthlyRent ?? 0,
            AnnualTaxes = request.AnnualTaxes ?? 0,
            AnnualInsurance = request.AnnualInsurance ?? 1800,
            MonthlyHoa = request.MonthlyHoa ?? 0,
            Bedrooms = request.Bedrooms ?? 3,
            Bathrooms = request.Bathrooms ?? 2,
            SquareFeet = request.SquareFeet,
            YearBuilt = request.YearBuilt ?? 2000
        };

        try
        {
            var result = await _supervisor.AnalyzePropertyAsync(
                property,
                request.Criteria,
                cancellationToken);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Analysis failed for {Address}", request.Address);
            return StatusCode(500, new { error = "Analysis failed", message = ex.Message });
        }
    }

    /// <summary>
    /// Get analysis status for a deal.
    /// </summary>
    [HttpGet("{dealId}/status")]
    [ProducesResponseType(typeof(DealStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<DealStatusResponse> GetStatus(string dealId)
    {
        // In production, this would query a persistent store
        return Ok(new DealStatusResponse
        {
            DealId = dealId,
            Status = "Completed",
            LastUpdated = DateTimeOffset.UtcNow
        });
    }
}

public class AnalyzeRequest
{
    public string Address { get; set; } = "";
    public decimal Price { get; set; }
    public decimal? MonthlyRent { get; set; }
    public decimal? AnnualTaxes { get; set; }
    public decimal? AnnualInsurance { get; set; }
    public decimal? MonthlyHoa { get; set; }
    public int? Bedrooms { get; set; }
    public int? Bathrooms { get; set; }
    public int? SquareFeet { get; set; }
    public int? YearBuilt { get; set; }
    public InvestmentCriteria? Criteria { get; set; }
}

public class DealStatusResponse
{
    public string DealId { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTimeOffset LastUpdated { get; set; }
}
