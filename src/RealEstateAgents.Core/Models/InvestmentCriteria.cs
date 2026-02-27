using System.Text.Json.Serialization;

namespace RealEstateAgents.Core.Models;

/// <summary>
/// Investment criteria for property filtering and analysis.
/// </summary>
public class InvestmentCriteria
{
    [JsonPropertyName("max_purchase_price")]
    public decimal MaxPurchasePrice { get; set; } = 300000;

    [JsonPropertyName("min_cash_flow_monthly")]
    public decimal MinCashFlowMonthly { get; set; } = 200;

    [JsonPropertyName("target_cap_rate")]
    public decimal TargetCapRate { get; set; } = 0.06m;

    [JsonPropertyName("min_cap_rate")]
    public decimal MinCapRate { get; set; } = 0.05m;

    [JsonPropertyName("max_grm")]
    public decimal MaxGrm { get; set; } = 15;

    [JsonPropertyName("min_dscr")]
    public decimal MinDscr { get; set; } = 1.25m;

    [JsonPropertyName("min_bedrooms")]
    public int MinBedrooms { get; set; } = 2;

    [JsonPropertyName("max_year_built")]
    public int MaxYearBuilt { get; set; } = 1990;

    [JsonPropertyName("target_markets")]
    public List<string> TargetMarkets { get; set; } = new();

    [JsonPropertyName("avoid_zip_codes")]
    public List<string> AvoidZipCodes { get; set; } = new();

    [JsonPropertyName("property_types")]
    public List<PropertyType> PropertyTypes { get; set; } = new() { PropertyType.SingleFamily };

    /// <summary>
    /// Down payment percentage for financing calculations.
    /// </summary>
    [JsonPropertyName("down_payment_percent")]
    public decimal DownPaymentPercent { get; set; } = 25;

    /// <summary>
    /// Interest rate for financing calculations.
    /// </summary>
    [JsonPropertyName("interest_rate")]
    public decimal InterestRate { get; set; } = 0.07m;

    /// <summary>
    /// Loan term in years.
    /// </summary>
    [JsonPropertyName("loan_term_years")]
    public int LoanTermYears { get; set; } = 30;

    /// <summary>
    /// Vacancy rate assumption.
    /// </summary>
    [JsonPropertyName("vacancy_rate")]
    public decimal VacancyRate { get; set; } = 0.05m;

    /// <summary>
    /// Maintenance reserve as percentage of gross rent.
    /// </summary>
    [JsonPropertyName("maintenance_reserve_rate")]
    public decimal MaintenanceReserveRate { get; set; } = 0.05m;

    /// <summary>
    /// Property management fee as percentage of gross rent.
    /// </summary>
    [JsonPropertyName("property_management_rate")]
    public decimal PropertyManagementRate { get; set; } = 0.08m;
}
