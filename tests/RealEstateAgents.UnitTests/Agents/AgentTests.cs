using Moq;
using RealEstateAgents.Core.Models;
using RealEstateAgents.Tools;
using Xunit;

namespace RealEstateAgents.UnitTests.Agents;

public class FinancialCalculatorToolTests
{
    private readonly FinancialCalculatorTool _calculator = new();

    [Fact]
    public void CalculateMetrics_StrongDeal_ReturnsPositiveCashFlow()
    {
        // Arrange
        var purchasePrice = 245000m;
        var monthlyRent = 2100m;
        var annualTaxes = 3200m;
        var annualInsurance = 1800m;

        // Act
        var metrics = _calculator.CalculateMetrics(
            purchasePrice,
            monthlyRent,
            annualTaxes,
            annualInsurance);

        // Assert
        Assert.True(metrics.CashFlowMonthly > 0, "Expected positive cash flow");
        Assert.True(metrics.CapRate > 0.05m, "Expected CAP rate > 5%");
        Assert.True(metrics.Dscr > 1.0m, "Expected DSCR > 1.0");
    }

    [Fact]
    public void CalculateMetrics_HighHOA_ReturnsLowerCashFlow()
    {
        // Arrange
        var purchasePrice = 300000m;
        var monthlyRent = 2000m;
        var annualTaxes = 4000m;
        var annualInsurance = 2000m;
        var monthlyHoa = 300m;

        // Act
        var metrics = _calculator.CalculateMetrics(
            purchasePrice,
            monthlyRent,
            annualTaxes,
            annualInsurance,
            monthlyHoa);

        // Assert
        // High HOA should reduce cash flow significantly
        var metricsWithoutHoa = _calculator.CalculateMetrics(
            purchasePrice, monthlyRent, annualTaxes, annualInsurance, 0);

        Assert.True(metrics.CashFlowMonthly < metricsWithoutHoa.CashFlowMonthly);
    }

    [Fact]
    public void CalculateMetrics_NegativeCashFlow_Deal_ReturnsNegativeCashFlow()
    {
        // Arrange - Overpriced property with low rent
        var purchasePrice = 350000m;
        var monthlyRent = 1500m;
        var annualTaxes = 5000m;
        var annualInsurance = 2400m;
        var monthlyHoa = 200m;

        // Act
        var metrics = _calculator.CalculateMetrics(
            purchasePrice,
            monthlyRent,
            annualTaxes,
            annualInsurance,
            monthlyHoa);

        // Assert
        Assert.True(metrics.CashFlowMonthly < 0, "Expected negative cash flow for overpriced property");
        Assert.True(metrics.CapRate < 0.04m, "Expected low CAP rate");
    }

    [Fact]
    public void CalculateMaxOffer_TargetCapRate_ReturnsCorrectOffer()
    {
        // Arrange
        var monthlyRent = 2000m;
        var annualTaxes = 3000m;
        var annualInsurance = 1800m;
        var targetCapRate = 0.06m;

        // Act
        var result = _calculator.CalculateMaxOffer(
            monthlyRent,
            annualTaxes,
            annualInsurance,
            0,
            targetCapRate);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.MaxOfferPrice > 0);
        Assert.True(result.MaxOfferPrice < 500000); // Sanity check
    }

    [Fact]
    public void CalculateMetrics_VariousInterestRates_AffectsCashFlow()
    {
        // Arrange
        var baseParams = new { purchasePrice = 250000m, monthlyRent = 2000m, annualTaxes = 3000m, annualInsurance = 1800m };

        // Act
        var metricsLowRate = _calculator.CalculateMetrics(
            baseParams.purchasePrice, baseParams.monthlyRent, baseParams.annualTaxes,
            baseParams.annualInsurance, 0, 25, 0.05m);

        var metricsHighRate = _calculator.CalculateMetrics(
            baseParams.purchasePrice, baseParams.monthlyRent, baseParams.annualTaxes,
            baseParams.annualInsurance, 0, 25, 0.09m);

        // Assert
        Assert.True(metricsLowRate.CashFlowMonthly > metricsHighRate.CashFlowMonthly,
            "Lower interest rate should result in higher cash flow");
    }
}
