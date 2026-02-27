using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace RealEstateAgents.Core.Models;

/// <summary>
/// Financial metrics for property investment analysis.
/// </summary>
public class FinancialMetrics
{
    [JsonPropertyName("cap_rate")]
    [Range(0, 0.5)]
    public decimal CapRate { get; set; }

    [JsonPropertyName("cash_flow_monthly")]
    public decimal CashFlowMonthly { get; set; }

    [JsonPropertyName("cash_flow_annual")]
    public decimal CashFlowAnnual => CashFlowMonthly * 12;

    [JsonPropertyName("cash_on_cash_return")]
    public decimal CashOnCashReturn { get; set; }

    [JsonPropertyName("dscr")]
    [Range(0, 3)]
    public decimal Dscr { get; set; }

    [JsonPropertyName("gross_rent_multiplier")]
    public decimal GrossRentMultiplier { get; set; }

    [JsonPropertyName("noi_annual")]
    public decimal NoiAnnual { get; set; }

    [JsonPropertyName("gross_scheduled_income")]
    public decimal GrossScheduledIncome { get; set; }

    [JsonPropertyName("operating_expenses")]
    public decimal OperatingExpenses { get; set; }

    [JsonPropertyName("total_investment")]
    public decimal TotalInvestment { get; set; }

    [JsonPropertyName("annual_debt_service")]
    public decimal AnnualDebtService { get; set; }
}

/// <summary>
/// Financial scenario modeling for sensitivity analysis.
/// </summary>
public class FinancialScenario
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("rent_adjustment")]
    public decimal RentAdjustment { get; set; }

    [JsonPropertyName("expense_adjustment")]
    public decimal ExpenseAdjustment { get; set; }

    [JsonPropertyName("vacancy_rate")]
    public decimal VacancyRate { get; set; }

    [JsonPropertyName("metrics")]
    public FinancialMetrics Metrics { get; set; } = new();
}
