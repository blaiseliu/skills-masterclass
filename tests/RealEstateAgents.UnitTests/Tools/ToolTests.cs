using RealEstateAgents.Core.Models;
using Xunit;

namespace RealEstateAgents.UnitTests.Tools;

public class PropertyModelTests
{
    [Fact]
    public void HasCriticalData_AllFieldsPresent_ReturnsTrue()
    {
        // Arrange
        var property = new Property
        {
            Address = "123 Main St, Atlanta GA",
            Price = 250000,
            MonthlyRent = 2000,
            AnnualTaxes = 3000,
            Bedrooms = 3,
            YearBuilt = 2000
        };

        // Act
        var result = property.HasCriticalData();

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void HasCriticalData_MissingPrice_ReturnsFalse()
    {
        // Arrange
        var property = new Property
        {
            Address = "123 Main St, Atlanta GA",
            Price = 0, // Missing
            MonthlyRent = 2000,
            AnnualTaxes = 3000,
            Bedrooms = 3,
            YearBuilt = 2000
        };

        // Act
        var result = property.HasCriticalData();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void GetMissingFields_AllPresent_ReturnsEmpty()
    {
        // Arrange
        var property = new Property
        {
            Address = "123 Main St",
            Price = 250000,
            MonthlyRent = 2000,
            AnnualTaxes = 3000,
            Bedrooms = 3,
            YearBuilt = 2000
        };

        // Act
        var missing = property.GetMissingFields();

        // Assert
        Assert.Empty(missing);
    }

    [Fact]
    public void GetMissingFields_MultipleMissing_ReturnsAll()
    {
        // Arrange
        var property = new Property
        {
            Address = "",  // Missing
            Price = 0,     // Missing
            MonthlyRent = 0, // Missing
            AnnualTaxes = 3000,
            Bedrooms = 0,  // Missing
            YearBuilt = 0  // Missing
        };

        // Act
        var missing = property.GetMissingFields();

        // Assert
        Assert.Contains("address", missing);
        Assert.Contains("price", missing);
        Assert.Contains("monthly_rent", missing);
        Assert.Contains("bedrooms", missing);
        Assert.Contains("year_built", missing);
    }

    [Fact]
    public void ToEmbeddingText_ReturnsFormattedString()
    {
        // Arrange
        var property = new Property
        {
            Address = "123 Main St",
            Bedrooms = 3,
            Bathrooms = 2,
            SquareFeet = 1500,
            YearBuilt = 2000,
            Price = 250000,
            Neighborhood = "Westside"
        };

        // Act
        var text = property.ToEmbeddingText();

        // Assert
        Assert.Contains("123 Main St", text);
        Assert.Contains("3 bed", text);
        Assert.Contains("2 bath", text);
        Assert.Contains("1500 sqft", text);
        Assert.Contains("2000", text);
        Assert.Contains("250000", text);
        Assert.Contains("Westside", text);
    }
}

public class FinancialMetricsTests
{
    [Fact]
    public void CashFlowAnnual_ReturnsCorrectValue()
    {
        // Arrange & Act
        var metrics = new FinancialMetrics
        {
            CashFlowMonthly = 500
        };

        // Assert
        Assert.Equal(6000, metrics.CashFlowAnnual);
    }
}

public class DealContextTests
{
    [Fact]
    public void HasAgentConflict_DifferentRecommendations_ReturnsTrue()
    {
        // Arrange
        var context = new DealContext
        {
            FinancialResult = new FinancialAnalysis { Recommendation = RecommendationType.Pass },
            DueDiligenceResult = new DueDiligenceResult { Recommendation = RecommendationType.Fail },
            ComplianceResult = new ComplianceResult { Recommendation = RecommendationType.Pass }
        };

        // Act
        var hasConflict = context.HasAgentConflict();

        // Assert
        Assert.True(hasConflict);
    }

    [Fact]
    public void HasAgentConflict_SameRecommendations_ReturnsFalse()
    {
        // Arrange
        var context = new DealContext
        {
            FinancialResult = new FinancialAnalysis { Recommendation = RecommendationType.Pass },
            DueDiligenceResult = new DueDiligenceResult { Recommendation = RecommendationType.Pass },
            ComplianceResult = new ComplianceResult { Recommendation = RecommendationType.Pass }
        };

        // Act
        var hasConflict = context.HasAgentConflict();

        // Assert
        Assert.False(hasConflict);
    }

    [Fact]
    public void GetAverageConfidence_MultipleAgents_ReturnsAverage()
    {
        // Arrange
        var context = new DealContext
        {
            FinancialResult = new FinancialAnalysis { Confidence = 0.8m },
            DueDiligenceResult = new DueDiligenceResult { Confidence = 0.7m },
            ComplianceResult = new ComplianceResult { Confidence = 0.9m }
        };

        // Act
        var avgConfidence = context.GetAverageConfidence();

        // Assert
        Assert.Equal(0.8m, avgConfidence);
    }

    [Fact]
    public void GetAllConditions_MultipleSources_ReturnsAll()
    {
        // Arrange
        var context = new DealContext
        {
            FinancialResult = new FinancialAnalysis { Conditions = new List<string> { "Condition 1" } },
            DueDiligenceResult = new DueDiligenceResult { Conditions = new List<string> { "Condition 2" } },
            ComplianceResult = new ComplianceResult { Conditions = new List<string> { "Condition 3" } }
        };

        // Act
        var conditions = context.GetAllConditions();

        // Assert
        Assert.Equal(3, conditions.Count);
        Assert.Contains("Condition 1", conditions);
        Assert.Contains("Condition 2", conditions);
        Assert.Contains("Condition 3", conditions);
    }
}
