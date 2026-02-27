using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace RealEstateAgents.Memory;

/// <summary>
/// Knowledge base for market data, financial models, and compliance rules.
/// </summary>
public class KnowledgeBase
{
    private readonly string _basePath;
    private readonly ILogger _logger;
    private readonly Dictionary<string, string> _cache = new();

    public KnowledgeBase(string basePath, ILogger<KnowledgeBase> logger)
    {
        _basePath = basePath;
        _logger = logger;
    }

    /// <summary>
    /// Get market knowledge for a specific location.
    /// </summary>
    public async Task<string> GetMarketKnowledge(string location, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"market:{location.ToLowerInvariant()}";

        if (_cache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var filePath = Path.Combine(_basePath, "markets", $"{SanitizeFileName(location)}.json");

        if (!File.Exists(filePath))
        {
            _logger.LogWarning("Market knowledge file not found: {FilePath}", filePath);
            return $"No specific knowledge available for {location}";
        }

        var content = await File.ReadAllTextAsync(filePath, cancellationToken);
        _cache[cacheKey] = content;

        return content;
    }

    /// <summary>
    /// Get regulatory knowledge for a specific state.
    /// </summary>
    public async Task<string> GetRegulatoryKnowledge(string state, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"regulatory:{state.ToLowerInvariant()}";

        if (_cache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var filePath = Path.Combine(_basePath, "compliance", "state_requirements", $"{state.ToLowerInvariant()}.md");

        if (!File.Exists(filePath))
        {
            // Try federal fallback
            var federalPath = Path.Combine(_basePath, "compliance", "fair_housing.md");
            if (File.Exists(federalPath))
            {
                return await File.ReadAllTextAsync(federalPath, cancellationToken);
            }

            return "No specific regulatory knowledge available";
        }

        var content = await File.ReadAllTextAsync(filePath, cancellationToken);
        _cache[cacheKey] = content;

        return content;
    }

    /// <summary>
    /// Get financial model documentation.
    /// </summary>
    public async Task<string> GetFinancialModel(string modelName = "base_calculations", CancellationToken cancellationToken = default)
    {
        var cacheKey = $"financial:{modelName}";

        if (_cache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var filePath = Path.Combine(_basePath, "financial_models", $"{modelName}.md");

        if (!File.Exists(filePath))
        {
            _logger.LogWarning("Financial model file not found: {FilePath}", filePath);
            return "Standard financial calculations apply";
        }

        var content = await File.ReadAllTextAsync(filePath, cancellationToken);
        _cache[cacheKey] = content;

        return content;
    }

    /// <summary>
    /// Get the market index for routing.
    /// </summary>
    public async Task<MarketIndex?> GetMarketIndex(CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(_basePath, "markets", "index.json");

        if (!File.Exists(filePath))
        {
            return null;
        }

        var content = await File.ReadAllTextAsync(filePath, cancellationToken);
        return JsonSerializer.Deserialize<MarketIndex>(content);
    }

    private static string SanitizeFileName(string input)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Join("_", input.Split(invalid)).ToLowerInvariant();
    }
}

public class MarketIndex
{
    public Dictionary<string, MarketInfo> Markets { get; set; } = new();
    public DefaultCriteria? DefaultCriteria { get; set; }
}

public class MarketInfo
{
    public string[] States { get; set; } = Array.Empty<string>();
    public string[] ZipPrefixes { get; set; } = Array.Empty<string>();
}

public class DefaultCriteria
{
    public decimal MinCapRate { get; set; }
    public decimal MaxPrice { get; set; }
}
