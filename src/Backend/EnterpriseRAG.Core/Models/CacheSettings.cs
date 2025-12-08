namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Configuration settings for semantic caching.
/// </summary>
public class CacheSettings
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Cache";

    /// <summary>
    /// Similarity threshold for semantic cache hits (0-1).
    /// Higher values require more similar queries to match.
    /// Default is 0.95 (95% similarity).
    /// </summary>
    public double SimilarityThreshold { get; set; } = 0.95;

    /// <summary>
    /// Default expiration time for cached responses.
    /// Default is 24 hours.
    /// </summary>
    public TimeSpan DefaultExpiry { get; set; } = TimeSpan.FromHours(24);

    /// <summary>
    /// Whether semantic caching is enabled.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Maximum number of cache entries to store.
    /// Oldest entries are evicted when limit is reached.
    /// Default is 10000.
    /// </summary>
    public int MaxEntries { get; set; } = 10000;
}

/// <summary>
/// Configuration settings for Redis connection.
/// </summary>
public class RedisSettings
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Redis";

    /// <summary>
    /// Redis connection string.
    /// Default is localhost:6379.
    /// </summary>
    public string ConnectionString { get; set; } = "localhost:6379";

    /// <summary>
    /// Default database index to use.
    /// </summary>
    public int DefaultDatabase { get; set; } = 0;

    /// <summary>
    /// Default expiration time for cached items.
    /// Default is 1 hour.
    /// </summary>
    public TimeSpan DefaultExpiry { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    /// Prefix for all cache keys.
    /// </summary>
    public string KeyPrefix { get; set; } = "rag:";

    /// <summary>
    /// Connection timeout in milliseconds.
    /// </summary>
    public int ConnectTimeout { get; set; } = 5000;

    /// <summary>
    /// Whether to abort on connection failure.
    /// </summary>
    public bool AbortOnConnectFail { get; set; } = false;
}
