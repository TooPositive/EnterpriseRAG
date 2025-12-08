namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Cached response from the semantic cache.
/// </summary>
public record CachedResponse(
    string OriginalQuery,
    ChatResponse Response,
    DateTime CachedAt
);

/// <summary>
/// Metrics for cache performance tracking.
/// </summary>
public record CacheMetrics(
    long TotalQueries,
    long CacheHits,
    long CacheMisses,
    double HitRate,
    decimal EstimatedCostSavings
);

/// <summary>
/// Internal model for storing semantic cache entries.
/// </summary>
public record SemanticCacheEntry(
    string Id,
    string Query,
    float[] Embedding,
    ChatResponse Response,
    DateTime CachedAt,
    DateTime ExpiresAt
);
