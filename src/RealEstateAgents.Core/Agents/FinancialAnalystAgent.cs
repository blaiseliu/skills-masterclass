using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using RealEstateAgents.Core.Communication;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Core.Agents;

/// <summary>
/// Agent responsible for financial analysis and investment metrics.
/// </summary>
public class FinancialAnalystAgent : BaseRealEstateAgent
{
    private readonly InvestmentCriteria _defaultCriteria;

    public override string Name => "FinancialAnalyst";
    public override string Role => "Investment Metrics and Underwriting";

    public override string SystemPrompt => """
        You are a senior real estate investment analyst specializing in single-family
        rental properties. Your expertise includes:

        - CAP rate and cash flow analysis
        - IRR and return projections
        - Rehab cost estimation
        - Offer price optimization

        Always provide:
        1. Exact calculations (never rounded)
        2. All assumptions clearly stated
        3. Conservative, base, and optimistic scenarios
        4. Maximum offer price with justification

        Never:
        - Round financial figures
        - Assume best-case scenarios
        - Skip the calculation steps
        - Recommend properties with negative cash flow
        """;

    public FinancialAnalystAgent(
        Kernel kernel,
        ILogger<FinancialAnalystAgent> logger,
        ITelemetry telemetry,
        InvestmentCriteria? criteria = null)
        : base(kernel, logger, telemetry)
    {
        _defaultCriteria = criteria ?? new InvestmentCriteria();
    }

    public override async Task<AgentResponse> ProcessAsync(
        AgentMessage message,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var property = message.GetData<Property>();
        var scoutResult = message.GetData<ScoutResult>("scoutResult");

        if (property == null)
        {
            return AgentResponse.FailureResponse(Name, "No property data in message");
        }

        try
        {
            var result = await AnalyzeFinancials(property, scoutResult, cancellationToken);

            stopwatch.Stop();

            return AgentResponse.SuccessResponse(
                Name,
                result,
                result.Confidence,
                stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "FinancialAnalyst failed for {Address}", property.Address);
            return AgentResponse.FailureResponse(Name, ex.Message);
        }
    }

    private async Task<FinancialAnalysis> AnalyzeFinancials(
        Property property,
        ScoutResult? scoutResult,
        CancellationToken cancellationToken)
    {
        var criteria = _defaultCriteria;

        // Calculate core metrics
        var metrics = CalculateMetrics(property, criteria);

        // Generate scenarios
        var scenarios = new List<FinancialScenario>
        {
            GenerateScenario("Conservative", property, criteria, -0.05m, 0.05m, 0.07m),
            GenerateScenario("Base", property, criteria, 0, 0, 0.05m),
            GenerateScenario("Optimistic", property, criteria, 0.03m, -0.03m, 0.03m)
        };

        // Calculate max offer
        var maxOffer = CalculateMaxOffer(property, metrics, scoutResult);

        // Determine recommendation
        var recommendation = DetermineRecommendation(metrics, criteria);

        // Estimate rehab if older property
        var rehabEstimate = EstimateRehab(property);

        // Generate conditions
        var conditions = GenerateConditions(metrics, criteria, property);

        // Calculate confidence
        var confidence = CalculateConfidence(metrics, scoutResult);

        return new FinancialAnalysis
        {
            Metrics = metrics,
            Scenarios = scenarios,
            MaxOfferPrice = maxOffer,
            Recommendation = recommendation,
            Confidence = confidence,
            Conditions = conditions,
            RehabEstimate = rehabEstimate
        };
    }

    private FinancialMetrics CalculateMetrics(Property property, InvestmentCriteria criteria)
    {
        var annualRent = property.MonthlyRent * 12;

        // Operating expenses
        var operatingExpenses = property.AnnualTaxes +
            property.AnnualInsurance +
            (property.MonthlyHoa * 12);

        // Reserves
        var vacancyReserve = annualRent * criteria.VacancyRate;
        var maintenanceReserve = annualRent * criteria.MaintenanceReserveRate;
        var managementFee = annualRent * criteria.PropertyManagementRate;

        var totalExpenses = operatingExpenses + vacancyReserve + maintenanceReserve + managementFee;

        // NOI
        var noi = annualRent - totalExpenses;

        // CAP Rate
        var capRate = property.Price > 0 ? noi / property.Price : 0;

        // Financing
        var downPayment = property.Price * (criteria.DownPaymentPercent / 100);
        var loanAmount = property.Price - downPayment;
        var annualDebtService = CalculateAnnualDebtService(
            loanAmount, criteria.InterestRate, criteria.LoanTermYears);

        // Cash flow
        var cashFlowAnnual = noi - annualDebtService;
        var cashFlowMonthly = cashFlowAnnual / 12;

        // Cash on cash return
        var closingCosts = property.Price * 0.03m;
        var totalInvestment = downPayment + closingCosts;
        var cashOnCash = totalInvestment > 0 ? cashFlowAnnual / totalInvestment : 0;

        // DSCR
        var dscr = annualDebtService > 0 ? noi / annualDebtService : 0;

        // GRM
        var grm = annualRent > 0 ? property.Price / annualRent : 0;

        return new FinancialMetrics
        {
            CapRate = capRate,
            CashFlowMonthly = cashFlowMonthly,
            CashOnCashReturn = cashOnCash,
            Dscr = dscr,
            GrossRentMultiplier = grm,
            NoiAnnual = noi,
            GrossScheduledIncome = annualRent,
            OperatingExpenses = totalExpenses,
            TotalInvestment = totalInvestment,
            AnnualDebtService = annualDebtService
        };
    }

    private decimal CalculateAnnualDebtService(decimal loanAmount, decimal interestRate, int termYears)
    {
        if (loanAmount <= 0) return 0;

        var monthlyRate = interestRate / 12;
        var numberOfPayments = termYears * 12;

        if (monthlyRate == 0) return loanAmount / termYears;

        var monthlyPayment = loanAmount *
            (monthlyRate * (decimal)Math.Pow((double)(1 + monthlyRate), numberOfPayments)) /
            ((decimal)Math.Pow((double)(1 + monthlyRate), numberOfPayments) - 1);

        return monthlyPayment * 12;
    }

    private FinancialScenario GenerateScenario(
        string name,
        Property property,
        InvestmentCriteria criteria,
        decimal rentAdjustment,
        decimal expenseAdjustment,
        decimal vacancyRate)
    {
        var adjustedRent = property.MonthlyRent * (1 + rentAdjustment);
        var adjustedProperty = new Property
        {
            Address = property.Address,
            Price = property.Price,
            MonthlyRent = adjustedRent,
            AnnualTaxes = property.AnnualTaxes * (1 + expenseAdjustment),
            AnnualInsurance = property.AnnualInsurance * (1 + expenseAdjustment),
            MonthlyHoa = property.MonthlyHoa,
            Bedrooms = property.Bedrooms,
            Bathrooms = property.Bathrooms,
            SquareFeet = property.SquareFeet,
            YearBuilt = property.YearBuilt
        };

        var adjustedCriteria = new InvestmentCriteria
        {
            VacancyRate = vacancyRate,
            MaintenanceReserveRate = criteria.MaintenanceReserveRate,
            PropertyManagementRate = criteria.PropertyManagementRate,
            DownPaymentPercent = criteria.DownPaymentPercent,
            InterestRate = criteria.InterestRate,
            LoanTermYears = criteria.LoanTermYears
        };

        return new FinancialScenario
        {
            Name = name,
            RentAdjustment = rentAdjustment,
            ExpenseAdjustment = expenseAdjustment,
            VacancyRate = vacancyRate,
            Metrics = CalculateMetrics(adjustedProperty, adjustedCriteria)
        };
    }

    private decimal? CalculateMaxOffer(Property property, FinancialMetrics metrics, ScoutResult? scoutResult)
    {
        // Start with asking price
        var maxOffer = property.Price;

        // Reduce if CAP rate is below target
        if (metrics.CapRate < _defaultCriteria.TargetCapRate)
        {
            var targetNoi = metrics.NoiAnnual;
            var priceForTargetCap = targetNoi / _defaultCriteria.TargetCapRate;
            maxOffer = Math.Min(maxOffer, priceForTargetCap);
        }

        // Reduce if cash flow is negative or below target
        if (metrics.CashFlowMonthly < _defaultCriteria.MinCashFlowMonthly)
        {
            var cashFlowGap = (_defaultCriteria.MinCashFlowMonthly - metrics.CashFlowMonthly) * 12;
            // Rough adjustment: reduce price to improve cash flow
            maxOffer = Math.Max(0, maxOffer - cashFlowGap * 10);
        }

        // Consider comps if available
        if (scoutResult?.Comps.Any() == true)
        {
            var avgCompPrice = scoutResult.Comps.Average(c => c.SalePrice);
            maxOffer = Math.Min(maxOffer, avgCompPrice * 1.05m); // Max 5% above comps
        }

        // Round to nearest $1000
        maxOffer = Math.Round(maxOffer / 1000) * 1000;

        // Don't exceed asking price
        return maxOffer < property.Price ? maxOffer : property.Price * 0.95m;
    }

    private RecommendationType DetermineRecommendation(FinancialMetrics metrics, InvestmentCriteria criteria)
    {
        if (metrics.CashFlowMonthly < 0)
            return RecommendationType.Fail;

        if (metrics.CapRate < criteria.MinCapRate)
            return RecommendationType.Fail;

        if (metrics.Dscr < criteria.MinDscr)
            return RecommendationType.Fail;

        if (metrics.CashFlowMonthly < criteria.MinCashFlowMonthly)
            return RecommendationType.PassWithConditions;

        if (metrics.CapRate < criteria.TargetCapRate)
            return RecommendationType.PassWithConditions;

        return RecommendationType.Pass;
    }

    private decimal EstimateRehab(Property property)
    {
        var baseRehab = 0m;
        var age = DateTime.Now.Year - property.YearBuilt;

        // Age-based rehab estimation
        if (age > 30) baseRehab += 15000;
        else if (age > 20) baseRehab += 10000;
        else if (age > 10) baseRehab += 5000;

        // Size-based adjustment
        var sqft = property.SquareFeet ?? 1500;
        if (sqft > 2000) baseRehab *= 1.3m;
        else if (sqft < 1000) baseRehab *= 0.8m;

        return baseRehab;
    }

    private List<string> GenerateConditions(FinancialMetrics metrics, InvestmentCriteria criteria, Property property)
    {
        var conditions = new List<string>();

        if (metrics.CapRate < criteria.TargetCapRate)
            conditions.Add($"CAP rate ({metrics.CapRate:P1}) below target ({criteria.TargetCapRate:P1})");

        if (metrics.CashFlowMonthly < criteria.MinCashFlowMonthly * 1.5m)
            conditions.Add($"Cash flow margin thin at ${metrics.CashFlowMonthly:N0}/month");

        if (metrics.Dscr < 1.3m)
            conditions.Add($"DSCR ({metrics.Dscr:F2}) indicates tight debt coverage");

        if (property.YearBuilt < 1990)
            conditions.Add($"Older home ({property.YearBuilt}) may require additional maintenance reserves");

        return conditions;
    }

    private decimal CalculateConfidence(FinancialMetrics metrics, ScoutResult? scoutResult)
    {
        var confidence = 0.5m;

        // Strong cash flow increases confidence
        if (metrics.CashFlowMonthly > 300) confidence += 0.15m;
        else if (metrics.CashFlowMonthly > 150) confidence += 0.1m;

        // Good CAP rate increases confidence
        if (metrics.CapRate > 0.07m) confidence += 0.15m;
        else if (metrics.CapRate > 0.06m) confidence += 0.1m;

        // Strong DSCR increases confidence
        if (metrics.Dscr > 1.4m) confidence += 0.1m;

        // Good scout data increases confidence
        if (scoutResult?.Confidence > 0.8m) confidence += 0.1m;

        return Math.Min(confidence, 0.95m);
    }
}
