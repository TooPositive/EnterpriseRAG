using EnterpriseRAG.Core.Models;

namespace EnterpriseRAG.Core.Interfaces;

/// <summary>
/// Semantic cache interface for caching chat responses based on query similarity.
/// </summary>
public interface ISemanticCache
{
    /// <summary>
    /// Get a cached response for a similar query.
    /// </summary>
    /// <param name="query">The query to search for.</param>
    /// <param name="queryEmbedding">The embedding vector of the query.</param>
    /// <param name="threshold">Similarity threshold (0-1). Default is 0.95.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Cached response if found with similarity above threshold, null otherwise.</returns>
    Task<CachedResponse?> GetSimilarAsync(
        string query,
        float[] queryEmbedding,
        double threshold = 0.95,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Store a query and its response in the semantic cache.
    /// </summary>
    /// <param name="query">The original query.</param>
    /// <param name="embedding">The embedding vector of the query.</param>
    /// <param name="response">The chat response to cache.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task SetAsync(
        string query,
        float[] embedding,
        ChatResponse response,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get cache metrics (hits, misses, hit rate, etc.).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Cache metrics.</returns>
    Task<CacheMetrics> GetMetricsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Clear all entries from the semantic cache.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ClearAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Record a cache query attempt (for metrics tracking).
    /// </summary>
    /// <param name="isHit">Whether the query resulted in a cache hit.</param>
    /// <param name="costSaved">Estimated cost saved if cache hit (0 if miss).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task RecordQueryAsync(bool isHit, decimal costSaved = 0, CancellationToken cancellationToken = default);
}
