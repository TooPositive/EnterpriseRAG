using EnterpriseRAG.AI.Cache;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace EnterpriseRAG.Tests.Unit;

public class SemanticCacheServiceTests
{
    private readonly Mock<ICacheService> _cacheServiceMock;
    private readonly Mock<ILogger<SemanticCacheService>> _loggerMock;
    private readonly CacheSettings _settings;
    private readonly SemanticCacheService _semanticCache;

    public SemanticCacheServiceTests()
    {
        _cacheServiceMock = new Mock<ICacheService>();
        _loggerMock = new Mock<ILogger<SemanticCacheService>>();

        _settings = new CacheSettings
        {
            Enabled = true,
            SimilarityThreshold = 0.95,
            DefaultExpiry = TimeSpan.FromHours(24),
            MaxEntries = 100
        };

        _semanticCache = new SemanticCacheService(
            _cacheServiceMock.Object,
            Options.Create(_settings),
            _loggerMock.Object);
    }

    [Fact]
    public async Task GetSimilarAsync_WhenDisabled_ReturnsNull()
    {
        // Arrange
        var disabledSettings = new CacheSettings { Enabled = false };
        var cache = new SemanticCacheService(
            _cacheServiceMock.Object,
            Options.Create(disabledSettings),
            _loggerMock.Object);

        // Act
        var result = await cache.GetSimilarAsync("test query", new float[1536]);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetSimilarAsync_WithNoEntries_ReturnsNull()
    {
        // Arrange - no setup needed, default behavior returns null

        // Act
        var result = await _semanticCache.GetSimilarAsync("test query", new float[1536]);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task SetAsync_WhenDisabled_DoesNotStore()
    {
        // Arrange
        var disabledSettings = new CacheSettings { Enabled = false };
        var cache = new SemanticCacheService(
            _cacheServiceMock.Object,
            Options.Create(disabledSettings),
            _loggerMock.Object);

        var response = CreateTestResponse();

        // Act
        await cache.SetAsync("test query", new float[1536], response);

        // Assert
        _cacheServiceMock.Verify(
            c => c.SetAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SetAsync_StoresEntry()
    {
        // Arrange
        var query = "test query";
        var embedding = new float[1536];
        var response = CreateTestResponse();

        // Act
        await _semanticCache.SetAsync(query, embedding, response);

        // Assert - verify SetAsync was called at least twice (once for entry, once for list)
        _cacheServiceMock.Verify(
            c => c.SetAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()),
            Times.AtLeast(2));
    }

    [Fact]
    public async Task GetMetricsAsync_WhenNoMetrics_ReturnsZeros()
    {
        // Arrange - default mock behavior returns null

        // Act
        var metrics = await _semanticCache.GetMetricsAsync();

        // Assert
        Assert.Equal(0, metrics.TotalQueries);
        Assert.Equal(0, metrics.CacheHits);
        Assert.Equal(0, metrics.CacheMisses);
        Assert.Equal(0, metrics.HitRate);
        Assert.Equal(0m, metrics.EstimatedCostSavings);
    }

    [Fact]
    public async Task RecordQueryAsync_CallsSetAsync()
    {
        // Arrange - default mock behavior is sufficient

        // Act
        await _semanticCache.RecordQueryAsync(true, 0.50m);

        // Assert
        _cacheServiceMock.Verify(
            c => c.SetAsync("semantic:metrics", It.IsAny<object>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ClearAsync_RemovesMetricsAndEntryList()
    {
        // Arrange - default mock behavior is sufficient

        // Act
        await _semanticCache.ClearAsync();

        // Assert
        _cacheServiceMock.Verify(c => c.RemoveAsync("semantic:entries", It.IsAny<CancellationToken>()), Times.Once);
        _cacheServiceMock.Verify(c => c.RemoveAsync("semantic:metrics", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void CosineSimilarity_IdenticalVectors_ReturnsOne()
    {
        // Arrange
        var vector = new float[] { 1.0f, 2.0f, 3.0f, 4.0f };

        // Act
        var similarity = CalculateCosineSimilarity(vector, vector);

        // Assert
        Assert.Equal(1.0, similarity, 5);
    }

    [Fact]
    public void CosineSimilarity_OrthogonalVectors_ReturnsZero()
    {
        // Arrange
        var vector1 = new float[] { 1.0f, 0.0f };
        var vector2 = new float[] { 0.0f, 1.0f };

        // Act
        var similarity = CalculateCosineSimilarity(vector1, vector2);

        // Assert
        Assert.Equal(0.0, similarity, 5);
    }

    [Fact]
    public void CosineSimilarity_SimilarVectors_ReturnsHighValue()
    {
        // Arrange
        var vector1 = new float[] { 1.0f, 2.0f, 3.0f };
        var vector2 = new float[] { 1.1f, 2.1f, 3.1f };

        // Act
        var similarity = CalculateCosineSimilarity(vector1, vector2);

        // Assert
        Assert.True(similarity > 0.99);
    }

    [Fact]
    public void Constructor_ThrowsOnNullCacheService()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new SemanticCacheService(null!, Options.Create(_settings), _loggerMock.Object));
    }

    [Fact]
    public void Constructor_ThrowsOnNullSettings()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new SemanticCacheService(_cacheServiceMock.Object, null!, _loggerMock.Object));
    }

    [Fact]
    public void Constructor_ThrowsOnNullLogger()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new SemanticCacheService(_cacheServiceMock.Object, Options.Create(_settings), null!));
    }

    private static ChatResponse CreateTestResponse()
    {
        return new ChatResponse(
            ConversationId: "test-conversation",
            Message: "Test response message",
            UI: null,
            Sources: new List<SourceDocument>(),
            Metrics: new ChatMetrics(
                TokensUsed: 100,
                EstimatedCost: 0.01m,
                CacheHit: false,
                RetrievedDocuments: 0,
                LatencyMs: 100
            )
        );
    }

    // Helper method to calculate cosine similarity (matching the implementation)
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
