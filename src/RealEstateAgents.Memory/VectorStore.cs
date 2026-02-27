using Microsoft.Extensions.Logging;
using RealEstateAgents.Core.Models;

namespace RealEstateAgents.Memory;

/// <summary>
/// Vector store for semantic property search.
/// </summary>
public class VectorStore
{
    private readonly IVectorDatabase _vectorDb;
    private readonly IEmbeddingClient _embeddingClient;
    private readonly ILogger _logger;

    public VectorStore(
        IVectorDatabase vectorDb,
        IEmbeddingClient embeddingClient,
        ILogger<VectorStore> logger)
    {
        _vectorDb = vectorDb;
        _embeddingClient = embeddingClient;
        _logger = logger;
    }

    /// <summary>
    /// Find similar properties using vector search.
    /// </summary>
    public async Task<List<SimilarProperty>> FindSimilarProperties(
        Property query,
        int k = 10,
        CancellationToken cancellationToken = default)
    {
        var embeddingText = query.ToEmbeddingText();
        var embedding = await _embeddingClient.EmbedAsync(embeddingText, cancellationToken);

        var results = await _vectorDb.SearchAsync(
            collection: "properties",
            embedding: embedding,
            k: k,
            cancellationToken: cancellationToken);

        return results.Select(r => new SimilarProperty
        {
            Property = r.Document as Property ?? new Property { Address = "Unknown" },
            SimilarityScore = r.Score
        }).ToList();
    }

    /// <summary>
    /// Index a property for vector search.
    /// </summary>
    public async Task IndexProperty(
        Property property,
        CancellationToken cancellationToken = default)
    {
        var embeddingText = property.ToEmbeddingText();
        var embedding = await _embeddingClient.EmbedAsync(embeddingText, cancellationToken);

        await _vectorDb.UpsertAsync(
            collection: "properties",
            id: property.Id,
            embedding: embedding,
            document: property,
            cancellationToken: cancellationToken);

        _logger.LogDebug("Indexed property {PropertyId}", property.Id);
    }

    /// <summary>
    /// Remove a property from the index.
    /// </summary>
    public async Task RemoveProperty(
        string propertyId,
        CancellationToken cancellationToken = default)
    {
        await _vectorDb.DeleteAsync(
            collection: "properties",
            id: propertyId,
            cancellationToken: cancellationToken);
    }
}

public interface IVectorDatabase
{
    Task<List<VectorSearchResult>> SearchAsync(
        string collection,
        float[] embedding,
        int k,
        CancellationToken cancellationToken = default);

    Task UpsertAsync(
        string collection,
        string id,
        float[] embedding,
        object document,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string collection,
        string id,
        CancellationToken cancellationToken = default);
}

public interface IEmbeddingClient
{
    Task<float[]> EmbedAsync(string text, CancellationToken cancellationToken = default);
}

public class VectorSearchResult
{
    public string Id { get; set; } = "";
    public object? Document { get; set; }
    public float Score { get; set; }
}

public class SimilarProperty
{
    public Property Property { get; set; } = null!;
    public float SimilarityScore { get; set; }
}
