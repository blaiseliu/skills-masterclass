using Microsoft.AspNetCore.Mvc;
using RealEstateAgents.Core.Models;
using RealEstateAgents.Tools;

namespace RealEstateAgents.Api.Controllers;

/// <summary>
/// Controller for financial analysis tools.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AnalysisController : ControllerBase
{
    private readonly FinancialCalculatorTool _calculator;
    private readonly ILogger<AnalysisController> _logger;

    public AnalysisController(
        FinancialCalculatorTool calculator,
        ILogger<AnalysisController> logger)
    {
        _calculator = calculator;
        _logger = logger;
    }

    /// <summary>
    /// Calculate investment metrics for given parameters.
    /// </summary>
    [HttpPost("metrics")]
    [ProducesResponseType(typeof(FinancialMetrics), StatusCodes.Status200OK)]
    public ActionResult<FinancialMetrics> CalculateMetrics([FromBody] MetricsRequest request)
    {
        var metrics = _calculator.CalculateMetrics(
            request.PurchasePrice,
            request.MonthlyRent,
            request.AnnualTaxes,
            request.AnnualInsurance,
            request.MonthlyHoa,
            request.DownPaymentPercent,
            request.InterestRate,
            request.LoanTermYears);

        return Ok(metrics);
    }

    /// <summary>
    /// Calculate maximum offer price for target metrics.
    /// </summary>
    [HttpPost("max-offer")]
    [ProducesResponseType(typeof(MaxOfferResult), StatusCodes.Status200OK)]
    public ActionResult<MaxOfferResult> CalculateMaxOffer([FromBody] MaxOfferRequest request)
    {
        var result = _calculator.CalculateMaxOffer(
            request.MonthlyRent,
            request.AnnualTaxes,
            request.AnnualInsurance,
            request.MonthlyHoa,
            request.TargetCapRate,
            request.MinCashFlow,
            request.DownPaymentPercent,
            request.InterestRate);

        return Ok(result);
    }
}

public class MetricsRequest
{
    public decimal PurchasePrice { get; set; }
    public decimal MonthlyRent { get; set; }
    public decimal AnnualTaxes { get; set; }
    public decimal AnnualInsurance { get; set; } = 1800;
    public decimal MonthlyHoa { get; set; } = 0;
    public decimal DownPaymentPercent { get; set; } = 25;
    public decimal InterestRate { get; set; } = 0.07m;
    public int LoanTermYears { get; set; } = 30;
}

public class MaxOfferRequest
{
    public decimal MonthlyRent { get; set; }
    public decimal AnnualTaxes { get; set; }
    public decimal AnnualInsurance { get; set; }
    public decimal MonthlyHoa { get; set; }
    public decimal TargetCapRate { get; set; } = 0.06m;
    public decimal MinCashFlow { get; set; } = 200;
    public decimal DownPaymentPercent { get; set; } = 25;
    public decimal InterestRate { get; set; } = 0.07m;
}
