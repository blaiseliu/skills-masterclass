using System.ComponentModel;
using Microsoft.SemanticKernel;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Tools;

/// <summary>
/// Tools for financial calculations and investment metrics.
/// </summary>
public class FinancialCalculatorTool
{
    [KernelFunction, Description("Calculate investment metrics for a property")]
    public FinancialMetrics CalculateMetrics(
        [Description("Purchase price in dollars")] decimal purchasePrice,
        [Description("Gross monthly rent")] decimal monthlyRent,
        [Description("Annual property taxes")] decimal annualTaxes,
        [Description("Annual insurance cost")] decimal annualInsurance,
        [Description("Monthly HOA fees (0 if none)")] decimal monthlyHoa = 0,
        [Description("Down payment percentage (default 25)")] decimal downPaymentPercent = 25,
        [Description("Interest rate as decimal (default 0.07)")] decimal interestRate = 0.07m,
        [Description("Loan term in years (default 30)")] int loanTermYears = 30,
        [Description("Vacancy rate as decimal (default 0.05)")] decimal vacancyRate = 0.05m,
        [Description("Maintenance reserve rate as decimal (default 0.05)")] decimal maintenanceReserveRate = 0.05m,
        [Description("Property management rate as decimal (default 0.08)")] decimal propertyManagementRate = 0.08m)
    {
        var annualRent = monthlyRent * 12;

        // Operating expenses
        var operatingExpenses = annualTaxes + annualInsurance + (monthlyHoa * 12);

        // Reserves
        var vacancyReserve = annualRent * vacancyRate;
        var maintenanceReserve = annualRent * maintenanceReserveRate;
        var managementFee = annualRent * propertyManagementRate;

        var totalExpenses = operatingExpenses + vacancyReserve + maintenanceReserve + managementFee;

        // NOI
        var noi = annualRent - totalExpenses;

        // CAP Rate
        var capRate = purchasePrice > 0 ? noi / purchasePrice : 0;

        // Financing
        var downPayment = purchasePrice * (downPaymentPercent / 100);
        var loanAmount = purchasePrice - downPayment;
        var annualDebtService = CalculateAnnualDebtService(loanAmount, interestRate, loanTermYears);

        // Cash flow
        var cashFlowAnnual = noi - annualDebtService;
        var cashFlowMonthly = cashFlowAnnual / 12;

        // Cash on cash return
        var closingCosts = purchasePrice * 0.03m;
        var totalInvestment = downPayment + closingCosts;
        var cashOnCash = totalInvestment > 0 ? cashFlowAnnual / totalInvestment : 0;

        // DSCR
        var dscr = annualDebtService > 0 ? noi / annualDebtService : 0;

        // GRM
        var grm = annualRent > 0 ? purchasePrice / annualRent : 0;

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

    [KernelFunction, Description("Calculate maximum offer price given target metrics")]
    public MaxOfferResult CalculateMaxOffer(
        [Description("Monthly rent")] decimal monthlyRent,
        [Description("Annual taxes")] decimal annualTaxes,
        [Description("Annual insurance")] decimal annualInsurance,
        [Description("Monthly HOA")] decimal monthlyHoa,
        [Description("Target CAP rate (default 0.06)")] decimal targetCapRate = 0.06m,
        [Description("Minimum monthly cash flow (default 200)")] decimal minCashFlow = 200,
        [Description("Down payment percentage")] decimal downPaymentPercent = 25,
        [Description("Interest rate")] decimal interestRate = 0.07m)
    {
        var annualRent = monthlyRent * 12;
        var fixedExpenses = annualTaxes + annualInsurance + (monthlyHoa * 12);
        var reserves = annualRent * 0.18m; // vacancy + maintenance + management
        var noi = annualRent - fixedExpenses - reserves;

        // Max price based on CAP rate
        var maxPriceByCap = noi / targetCapRate;

        // Max price based on cash flow
        // Work backwards from cash flow requirement
        var requiredNoi = minCashFlow * 12;
        var loanFactor = CalculateLoanPaymentFactor(interestRate, 30);
        var maxDebtService = noi - requiredNoi;
        var maxLoan = maxDebtService / loanFactor;
        var maxPriceByCashFlow = maxLoan / (1 - downPaymentPercent / 100);

        var maxOffer = Math.Min(maxPriceByCap, maxPriceByCashFlow);

        return new MaxOfferResult
        {
            MaxOfferPrice = Math.Round(maxOffer / 1000) * 1000,
            CapRateAtMaxOffer = noi / maxOffer,
            CashFlowAtMaxOffer = (noi - (maxOffer * (1 - downPaymentPercent / 100) * loanFactor)) / 12,
            LimitingFactor = maxPriceByCap < maxPriceByCashFlow ? "CAP Rate" : "Cash Flow"
        };
    }

    [KernelFunction, Description("Calculate IRR for an investment")]
    public IrrResult CalculateIrr(
        [Description("Initial investment")] decimal initialInvestment,
        [Description("Annual cash flows (list)")] List<decimal> annualCashFlows,
        [Description("Sale price at end")] decimal salePrice,
        [Description("Holding period in years")] int holdingYears)
    {
        // Simple IRR approximation using Newton-Raphson
        var cashFlows = new List<decimal> { -initialInvestment };
        cashFlows.AddRange(annualCashFlows.Take(holdingYears - 1));
        cashFlows.Add(annualCashFlows.Skip(holdingYears - 1).FirstOrDefault() + salePrice);

        var irr = ApproximateIrr(cashFlows);

        return new IrrResult
        {
            Irr = irr,
            Npv = CalculateNpv(cashFlows, irr),
            CashOnCashMultiplier = (cashFlows.Sum() + initialInvestment) / initialInvestment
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

    private decimal CalculateLoanPaymentFactor(decimal interestRate, int termYears)
    {
        var monthlyRate = interestRate / 12;
        var numberOfPayments = termYears * 12;

        if (monthlyRate == 0) return 1m / (termYears * 12);

        return (monthlyRate * (decimal)Math.Pow((double)(1 + monthlyRate), numberOfPayments)) /
            ((decimal)Math.Pow((double)(1 + monthlyRate), numberOfPayments) - 1) * 12;
    }

    private decimal ApproximateIrr(List<decimal> cashFlows)
    {
        var rate = 0.1m;
        const int maxIterations = 100;
        const decimal tolerance = 0.0001m;

        for (int i = 0; i < maxIterations; i++)
        {
            var npv = CalculateNpv(cashFlows, rate);
            var derivative = CalculateNpvDerivative(cashFlows, rate);

            if (Math.Abs(derivative) < 0.0001m) break;

            var newRate = rate - npv / derivative;

            if (Math.Abs(newRate - rate) < tolerance)
                return newRate;

            rate = newRate;
        }

        return rate;
    }

    private decimal CalculateNpv(List<decimal> cashFlows, decimal rate)
    {
        decimal npv = 0;
        for (int i = 0; i < cashFlows.Count; i++)
        {
            npv += cashFlows[i] / (decimal)Math.Pow((double)(1 + rate), i);
        }
        return npv;
    }

    private decimal CalculateNpvDerivative(List<decimal> cashFlows, decimal rate)
    {
        decimal derivative = 0;
        for (int i = 1; i < cashFlows.Count; i++)
        {
            derivative -= i * cashFlows[i] / (decimal)Math.Pow((double)(1 + rate), i + 1);
        }
        return derivative;
    }
}

public class MaxOfferResult
{
    public decimal MaxOfferPrice { get; set; }
    public decimal CapRateAtMaxOffer { get; set; }
    public decimal CashFlowAtMaxOffer { get; set; }
    public string LimitingFactor { get; set; } = "";
}

public class IrrResult
{
    public decimal Irr { get; set; }
    public decimal Npv { get; set; }
    public decimal CashOnCashMultiplier { get; set; }
}
