using System.Text.Json;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseRAG.AI.Cache;

/// <summary>
/// Semantic cache service that stores and retrieves chat responses
/// based on query embedding similarity.
/// </summary>
public class SemanticCacheService : ISemanticCache
{
    private readonly ICacheService _cacheService;
    private readonly CacheSettings _settings;
    private readonly ILogger<SemanticCacheService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    // Cache keys
    private const string CacheEntriesListKey = "semantic:entries";
    private const string CacheMetricsKey = "semantic:metrics";
    private const string CacheEntryPrefix = "semantic:entry:";

    public SemanticCacheService(
        ICacheService cacheService,
        IOptions<CacheSettings> settings,
        ILogger<SemanticCacheService> logger)
    {
        _cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
        _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        _logger.LogInformation(
            "SemanticCacheService initialized. Enabled: {Enabled}, Threshold: {Threshold}, MaxEntries: {MaxEntries}",
            _settings.Enabled,
            _settings.SimilarityThreshold,
            _settings.MaxEntries);
    }

    /// <inheritdoc />
    public async Task<CachedResponse?> GetSimilarAsync(
        string query,
        float[] queryEmbedding,
        double threshold = 0.95,
        CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled)
        {
            _logger.LogDebug("Semantic cache is disabled, returning null");
            return null;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        ArgumentNullException.ThrowIfNull(queryEmbedding);

        try
        {
            // Get the list of cache entry IDs
            var entryList = await _cacheService.GetAsync<CacheEntryList>(CacheEntriesListKey, cancellationToken);
            if (entryList == null || entryList.EntryIds.Count == 0)
            {
                _logger.LogDebug("No cached entries found");
                return null;
            }

            // Use configured threshold if not explicitly provided
            var effectiveThreshold = threshold == 0.95 ? _settings.SimilarityThreshold : threshold;

            CachedResponse? bestMatch = null;
            double bestSimilarity = 0;

            // Search through cached entries for similar embeddings
            foreach (var entryId in entryList.EntryIds)
            {
                var entry = await _cacheService.GetAsync<SemanticCacheEntry>(
                    $"{CacheEntryPrefix}{entryId}",
                    cancellationToken);

                if (entry == null)
                {
                    continue;
                }

                // Check if entry has expired
                if (entry.ExpiresAt < DateTime.UtcNow)
                {
                    _logger.LogDebug("Cache entry {EntryId} has expired, skipping", entryId);
                    continue;
                }

                // Calculate cosine similarity
                var similarity = CalculateCosineSimilarity(queryEmbedding, entry.Embedding);

                _logger.LogDebug(
                    "Query similarity to cached entry {EntryId}: {Similarity:F4}",
                    entryId,
                    similarity);

                if (similarity >= effectiveThreshold && similarity > bestSimilarity)
                {
                    bestSimilarity = similarity;
                    bestMatch = new CachedResponse(entry.Query, entry.Response, entry.CachedAt);
                }
            }

            if (bestMatch != null)
            {
                _logger.LogInformation(
                    "Semantic cache hit! Similarity: {Similarity:F4}, Original query: {OriginalQuery}",
                    bestSimilarity,
                    bestMatch.OriginalQuery);
            }
            else
            {
                _logger.LogDebug(
                    "No semantic cache hit found. Best similarity: {BestSimilarity:F4}, Threshold: {Threshold}",
                    bestSimilarity,
                    effectiveThreshold);
            }

            return bestMatch;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching semantic cache for query: {Query}", query);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task SetAsync(
        string query,
        float[] embedding,
        ChatResponse response,
        CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled)
        {
            _logger.LogDebug("Semantic cache is disabled, not caching response");
            return;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        ArgumentNullException.ThrowIfNull(embedding);
        ArgumentNullException.ThrowIfNull(response);

        try
        {
            var entryId = Guid.NewGuid().ToString("N");
            var now = DateTime.UtcNow;
            var expiresAt = now.Add(_settings.DefaultExpiry);

            var entry = new SemanticCacheEntry(
                Id: entryId,
                Query: query,
                Embedding: embedding,
                Response: response,
                CachedAt: now,
                ExpiresAt: expiresAt);

            // Store the entry
            await _cacheService.SetAsync(
                $"{CacheEntryPrefix}{entryId}",
                entry,
                _settings.DefaultExpiry,
                cancellationToken);

            // Add to entry list
            var entryList = await _cacheService.GetAsync<CacheEntryList>(CacheEntriesListKey, cancellationToken)
                ?? new CacheEntryList(new List<string>());

            entryList.EntryIds.Add(entryId);

            // Enforce max entries limit (remove oldest entries if needed)
            while (entryList.EntryIds.Count > _settings.MaxEntries)
            {
                var oldestId = entryList.EntryIds[0];
                entryList.EntryIds.RemoveAt(0);
                await _cacheService.RemoveAsync($"{CacheEntryPrefix}{oldestId}", cancellationToken);
                _logger.LogDebug("Removed oldest cache entry {EntryId} to maintain max entries limit", oldestId);
            }

            // Store updated entry list (with longer expiry to persist index)
            await _cacheService.SetAsync(
                CacheEntriesListKey,
                entryList,
                TimeSpan.FromDays(7),
                cancellationToken);

            _logger.LogInformation(
                "Cached response for query. EntryId: {EntryId}, ExpiresAt: {ExpiresAt}, TotalEntries: {TotalEntries}",
                entryId,
                expiresAt,
                entryList.EntryIds.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error caching response for query: {Query}", query);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<CacheMetrics> GetMetricsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var metrics = await _cacheService.GetAsync<StoredCacheMetrics>(CacheMetricsKey, cancellationToken)
                ?? new StoredCacheMetrics(0, 0, 0, 0m);

            var hitRate = metrics.TotalQueries > 0
                ? (double)metrics.CacheHits / metrics.TotalQueries
                : 0;

            return new CacheMetrics(
                TotalQueries: metrics.TotalQueries,
                CacheHits: metrics.CacheHits,
                CacheMisses: metrics.CacheMisses,
                HitRate: hitRate,
                EstimatedCostSavings: metrics.EstimatedCostSavings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting cache metrics");
            return new CacheMetrics(0, 0, 0, 0, 0m);
        }
    }

    /// <inheritdoc />
    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // Get entry list and remove all entries
            var entryList = await _cacheService.GetAsync<CacheEntryList>(CacheEntriesListKey, cancellationToken);
            if (entryList != null)
            {
                foreach (var entryId in entryList.EntryIds)
                {
                    await _cacheService.RemoveAsync($"{CacheEntryPrefix}{entryId}", cancellationToken);
                }
            }

            // Remove the entry list itself
            await _cacheService.RemoveAsync(CacheEntriesListKey, cancellationToken);

            // Reset metrics
            await _cacheService.RemoveAsync(CacheMetricsKey, cancellationToken);

            _logger.LogInformation("Semantic cache cleared");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error clearing semantic cache");
            throw;
        }
    }

    /// <inheritdoc />
    public async Task RecordQueryAsync(bool isHit, decimal costSaved = 0, CancellationToken cancellationToken = default)
    {
        try
        {
            var metrics = await _cacheService.GetAsync<StoredCacheMetrics>(CacheMetricsKey, cancellationToken)
                ?? new StoredCacheMetrics(0, 0, 0, 0m);

            var updatedMetrics = new StoredCacheMetrics(
                TotalQueries: metrics.TotalQueries + 1,
                CacheHits: isHit ? metrics.CacheHits + 1 : metrics.CacheHits,
                CacheMisses: isHit ? metrics.CacheMisses : metrics.CacheMisses + 1,
                EstimatedCostSavings: metrics.EstimatedCostSavings + costSaved);

            // Store with long expiry to persist metrics
            await _cacheService.SetAsync(
                CacheMetricsKey,
                updatedMetrics,
                TimeSpan.FromDays(30),
                cancellationToken);

            _logger.LogDebug(
                "Recorded cache query. Hit: {IsHit}, CostSaved: ${CostSaved:F6}, TotalHits: {TotalHits}, TotalMisses: {TotalMisses}",
                isHit,
                costSaved,
                updatedMetrics.CacheHits,
                updatedMetrics.CacheMisses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording cache query metrics");
            // Don't throw - metrics recording shouldn't break the main flow
        }
    }

    /// <summary>
    /// Calculate the cosine similarity between two vectors.
    /// </summary>
    private static double CalculateCosineSimilarity(float[] vectorA, float[] vectorB)
    {
        if (vectorA.Length != vectorB.Length)
        {
            throw new ArgumentException("Vectors must have the same length");
        }

        double dotProduct = 0;
        double magnitudeA = 0;
        double magnitudeB = 0;

        for (int i = 0; i < vectorA.Length; i++)
        {
            dotProduct += vectorA[i] * vectorB[i];
            magnitudeA += vectorA[i] * vectorA[i];
            magnitudeB += vectorB[i] * vectorB[i];
        }

        magnitudeA = Math.Sqrt(magnitudeA);
        magnitudeB = Math.Sqrt(magnitudeB);

        if (magnitudeA == 0 || magnitudeB == 0)
        {
            return 0;
        }

        return dotProduct / (magnitudeA * magnitudeB);
    }
}

/// <summary>
/// Internal model for storing cache entry IDs.
/// </summary>
internal record CacheEntryList(List<string> EntryIds);

/// <summary>
/// Internal model for storing cache metrics.
/// </summary>
internal record StoredCacheMetrics(
    long TotalQueries,
    long CacheHits,
    long CacheMisses,
    decimal EstimatedCostSavings);
