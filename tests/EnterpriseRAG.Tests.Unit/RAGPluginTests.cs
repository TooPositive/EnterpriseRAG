using EnterpriseRAG.AI.Plugins;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseRAG.Tests.Unit;

public class RAGPluginTests
{
    private readonly Mock<IEmbeddingService> _embeddingServiceMock;
    private readonly Mock<IVectorRepository> _vectorRepositoryMock;
    private readonly Mock<ILogger<RAGPlugin>> _loggerMock;
    private readonly RAGPlugin _plugin;

    public RAGPluginTests()
    {
        _embeddingServiceMock = new Mock<IEmbeddingService>();
        _vectorRepositoryMock = new Mock<IVectorRepository>();
        _loggerMock = new Mock<ILogger<RAGPlugin>>();

        _plugin = new RAGPlugin(
            _embeddingServiceMock.Object,
            _vectorRepositoryMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task SearchDocumentsAsync_WithEmptyQuery_ReturnsNoQueryMessage()
    {
        // Arrange
        var query = "";

        // Act
        var result = await _plugin.SearchDocumentsAsync(query);

        // Assert
        Assert.Equal("No search query provided.", result);
    }

    [Fact]
    public async Task SearchDocumentsAsync_WithWhitespaceQuery_ReturnsNoQueryMessage()
    {
        // Arrange
        var query = "   ";

        // Act
        var result = await _plugin.SearchDocumentsAsync(query);

        // Assert
        Assert.Equal("No search query provided.", result);
    }

    [Fact]
    public async Task SearchDocumentsAsync_WithValidQuery_GeneratesEmbedding()
    {
        // Arrange
        var query = "What is our refund policy?";
        var mockEmbedding = new float[1536];
        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingAsync(query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(mockEmbedding);

        _vectorRepositoryMock
            .Setup(v => v.SearchSimilarAsync(mockEmbedding, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SourceDocument>());

        // Act
        await _plugin.SearchDocumentsAsync(query);

        // Assert
        _embeddingServiceMock.Verify(
            e => e.GenerateEmbeddingAsync(query, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SearchDocumentsAsync_WithNoResults_ReturnsNotFoundMessage()
    {
        // Arrange
        var query = "Something that doesn't exist";
        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingAsync(query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new float[1536]);

        _vectorRepositoryMock
            .Setup(v => v.SearchSimilarAsync(It.IsAny<float[]>(), 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SourceDocument>());

        // Act
        var result = await _plugin.SearchDocumentsAsync(query);

        // Assert
        Assert.Contains("No relevant documents found", result);
    }

    [Fact]
    public async Task SearchDocumentsAsync_WithResultsBelowThreshold_ReturnsNotFoundMessage()
    {
        // Arrange
        var query = "Low relevance query";
        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingAsync(query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new float[1536]);

        // Results with low relevance scores (below 0.4 threshold)
        var lowRelevanceResults = new List<SourceDocument>
        {
            new SourceDocument("1", "Doc 1", "Some content", 0.2),
            new SourceDocument("2", "Doc 2", "Other content", 0.3)
        };

        _vectorRepositoryMock
            .Setup(v => v.SearchSimilarAsync(It.IsAny<float[]>(), 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lowRelevanceResults);

        // Act
        var result = await _plugin.SearchDocumentsAsync(query);

        // Assert
        Assert.Contains("No relevant documents found", result);
    }

    [Fact]
    public async Task SearchDocumentsAsync_WithRelevantResults_ReturnsFormattedContext()
    {
        // Arrange
        var query = "What is the refund policy?";
        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingAsync(query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new float[1536]);

        var relevantResults = new List<SourceDocument>
        {
            new SourceDocument("1", "Refund Policy", "Our refund policy allows returns within 30 days.", 0.9),
            new SourceDocument("2", "Return Guidelines", "Items must be in original condition.", 0.85)
        };

        _vectorRepositoryMock
            .Setup(v => v.SearchSimilarAsync(It.IsAny<float[]>(), 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(relevantResults);

        // Act
        var result = await _plugin.SearchDocumentsAsync(query);

        // Assert
        Assert.Contains("Refund Policy", result);
        Assert.Contains("Return Guidelines", result);
        Assert.Contains("returns within 30 days", result);
    }

    [Fact]
    public async Task SearchDocumentsAsync_StoresLastRetrievedSources()
    {
        // Arrange
        var query = "Test query";
        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingAsync(query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new float[1536]);

        var results = new List<SourceDocument>
        {
            new SourceDocument("1", "Test Doc", "Content", 0.95)
        };

        _vectorRepositoryMock
            .Setup(v => v.SearchSimilarAsync(It.IsAny<float[]>(), 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(results);

        // Act
        await _plugin.SearchDocumentsAsync(query);

        // Assert
        Assert.Single(_plugin.LastRetrievedSources);
        Assert.Equal("Test Doc", _plugin.LastRetrievedSources[0].Title);
    }

    [Fact]
    public async Task ClearLastRetrievedSources_ClearsStoredSources()
    {
        // Arrange - need to run a search first
        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new float[1536]);

        _vectorRepositoryMock
            .Setup(v => v.SearchSimilarAsync(It.IsAny<float[]>(), 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SourceDocument>
            {
                new SourceDocument("1", "Doc", "Content", 0.9)
            });

        await _plugin.SearchDocumentsAsync("query");
        Assert.Single(_plugin.LastRetrievedSources);

        // Act
        _plugin.ClearLastRetrievedSources();

        // Assert
        Assert.Empty(_plugin.LastRetrievedSources);
    }

    [Fact]
    public async Task SearchDocumentsAsync_OnException_ReturnsErrorMessage()
    {
        // Arrange
        var query = "Test query";
        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingAsync(query, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Embedding service error"));

        // Act
        var result = await _plugin.SearchDocumentsAsync(query);

        // Assert
        Assert.Contains("error occurred", result);
    }
}
