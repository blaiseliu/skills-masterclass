using RealEstateAgents.Compliance;
using Xunit;

namespace RealEstateAgents.UnitTests.Compliance;

public class FairHousingValidatorTests
{
    private readonly FairHousingValidator _validator;

    public FairHousingValidatorTests()
    {
        _validator = new FairHousingValidator(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<FairHousingValidator>.Instance);
    }

    [Theory]
    [InlineData("This property is perfect for families")]
    [InlineData("Great neighborhood for young professionals")]
    [InlineData("Ideal for retirees looking for quiet living")]
    [InlineData("Safe neighborhood with low crime")]
    [InlineData("Up and coming area with great potential")]
    [InlineData("Gentrifying neighborhood")]
    [InlineData("Quality of residents is excellent")]
    [InlineData("Children welcome in this community")]
    public void Validate_DiscriminatoryLanguage_ReturnsInvalid(string text)
    {
        // Act
        var result = _validator.Validate(text);

        // Assert
        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Violations);
    }

    [Theory]
    [InlineData("3 bedroom, 2 bathroom single family home")]
    [InlineData("Recently renovated kitchen with new appliances")]
    [InlineData("Close to downtown and public transit")]
    [InlineData("Established neighborhood with mature trees")]
    [InlineData("Spacious layout with open floor plan")]
    [InlineData("Property features include hardwood floors")]
    public void Validate_NeutralLanguage_ReturnsValid(string text)
    {
        // Act
        var result = _validator.Validate(text);

        // Assert
        Assert.True(result.IsValid);
        Assert.Empty(result.Violations);
    }

    [Fact]
    public void Validate_MultipleViolations_ReturnsAll()
    {
        // Arrange
        var text = "Perfect for families in a safe neighborhood, great for young professionals";

        // Act
        var result = _validator.Validate(text);

        // Assert
        Assert.False(result.IsValid);
        Assert.True(result.Violations.Count >= 2);
    }

    [Fact]
    public void Sanitize_DiscriminatoryLanguage_ReturnsCleanText()
    {
        // Arrange
        var text = "This is a good for families home in a safe neighborhood";

        // Act
        var sanitized = _validator.Sanitize(text);

        // Assert
        Assert.DoesNotContain("good for families", sanitized.ToLower());
        Assert.DoesNotContain("safe neighborhood", sanitized.ToLower());
    }
}

public class SecComplianceCheckerTests
{
    private readonly SecComplianceChecker _checker;

    public SecComplianceCheckerTests()
    {
        _checker = new SecComplianceChecker(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<SecComplianceChecker>.Instance);
    }

    [Theory]
    [InlineData("This investment is guaranteed to return 15%")]
    [InlineData("Risk-free investment opportunity")]
    [InlineData("This property will appreciate 10% annually")]
    [InlineData("You will never lose money on this deal")]
    public void Validate_GuaranteeLanguage_ReturnsInvalid(string text)
    {
        // Act
        var result = _checker.Validate(text);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.Type == SecIssueType.GuaranteeOrPromise);
    }

    [Theory]
    [InlineData("Expected cash flow is $300 per month based on current rents")]
    [InlineData("Projected CAP rate of 6.5% using market assumptions")]
    [InlineData("Analysis indicates potential for positive returns")]
    public void Validate_ProjectionLanguage_ReturnsValid(string text)
    {
        // Act
        var result = _checker.Validate(text);

        // Assert
        // Should be valid as long as it doesn't make guarantees
        Assert.True(result.IsValid || !result.Issues.Any(i => i.Severity == SeverityLevel.Critical));
    }

    [Fact]
    public void AddDisclosures_InvestmentContext_AddsRequiredDisclosures()
    {
        // Arrange
        var text = "Expected annual return of 8%";

        // Act
        var result = _checker.AddDisclosures(text, isInvestmentContext: true);

        // Assert
        Assert.Contains("disclosure", result.ToLower());
    }
}

public class ConstraintsEngineTests
{
    private readonly ConstraintsEngine _engine;

    public ConstraintsEngineTests()
    {
        _engine = new ConstraintsEngine(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<ConstraintsEngine>.Instance);
    }

    [Fact]
    public void Validate_MaxPriceConstraint_EnforcesLimit()
    {
        // Arrange
        var context = new ConstraintContext { Price = 350000 };

        // Act
        var results = _engine.ValidateAll(context);

        // Assert
        var priceConstraint = results.FirstOrDefault(r => r.ConstraintId == "F1");
        Assert.NotNull(priceConstraint);
        Assert.False(priceConstraint.IsValid);
    }

    [Fact]
    public void Validate_BelowMaxPrice_ReturnsValid()
    {
        // Arrange
        var context = new ConstraintContext { Price = 250000 };

        // Act
        var results = _engine.ValidateAll(context);

        // Assert
        var priceConstraint = results.FirstOrDefault(r => r.ConstraintId == "F1");
        Assert.NotNull(priceConstraint);
        Assert.True(priceConstraint.IsValid);
    }

    [Fact]
    public void Validate_ForbiddenContent_ReturnsInvalid()
    {
        // Arrange
        var context = new ConstraintContext
        {
            OutputText = "This is good for families"
        };

        // Act
        var results = _engine.ValidateAll(context);

        // Assert
        var complianceConstraint = results.FirstOrDefault(r => r.ConstraintId == "C1");
        Assert.NotNull(complianceConstraint);
        Assert.False(complianceConstraint.IsValid);
    }
}
