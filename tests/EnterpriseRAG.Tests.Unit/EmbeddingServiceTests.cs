using EnterpriseRAG.AI.Services;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Moq;

namespace EnterpriseRAG.Tests.Unit;

public class EmbeddingServiceTests
{
    private readonly EmbeddingService _embeddingService;
    private readonly Mock<ILogger<EmbeddingService>> _loggerMock;

    public EmbeddingServiceTests()
    {
        // Create mock settings with no Azure AI config (mock mode)
        var settings = new AzureAISettings
        {
            Endpoint = "",
            ApiKey = "",
            ChatDeploymentName = "gpt-4o",
            EmbeddingDeploymentName = "text-embedding-3-small"
        };
        var optionsMock = Options.Create(settings);

        _loggerMock = new Mock<ILogger<EmbeddingService>>();

        // Create a minimal Kernel for testing (no services configured = mock mode)
        var kernel = Kernel.CreateBuilder().Build();

        _embeddingService = new EmbeddingService(kernel, optionsMock, _loggerMock.Object);
    }

    [Fact]
    public async Task GenerateEmbeddingAsync_InMockMode_ReturnsValidEmbedding()
    {
        // Arrange
        var text = "Hello, world!";

        // Act
        var embedding = await _embeddingService.GenerateEmbeddingAsync(text);

        // Assert
        Assert.NotNull(embedding);
        Assert.Equal(1536, embedding.Length); // text-embedding-3-small dimension
    }

    [Fact]
    public async Task GenerateEmbeddingAsync_SameText_ReturnsDeterministicEmbedding()
    {
        // Arrange
        var text = "Deterministic test";

        // Act
        var embedding1 = await _embeddingService.GenerateEmbeddingAsync(text);
        var embedding2 = await _embeddingService.GenerateEmbeddingAsync(text);

        // Assert
        Assert.Equal(embedding1, embedding2);
    }

    [Fact]
    public async Task GenerateEmbeddingAsync_DifferentTexts_ReturnsDifferentEmbeddings()
    {
        // Arrange
        var text1 = "First text";
        var text2 = "Second text";

        // Act
        var embedding1 = await _embeddingService.GenerateEmbeddingAsync(text1);
        var embedding2 = await _embeddingService.GenerateEmbeddingAsync(text2);

        // Assert
        Assert.NotEqual(embedding1, embedding2);
    }

    [Fact]
    public async Task GenerateEmbeddingAsync_EmptyText_ThrowsArgumentException()
    {
        // Arrange
        var text = "";

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _embeddingService.GenerateEmbeddingAsync(text));
    }

    [Fact]
    public async Task GenerateEmbeddingAsync_NullText_ThrowsArgumentException()
    {
        // Arrange
        string? text = null;

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _embeddingService.GenerateEmbeddingAsync(text!));
    }

    [Fact]
    public async Task GenerateEmbeddingsAsync_InMockMode_ReturnsValidEmbeddings()
    {
        // Arrange
        var texts = new[] { "First text", "Second text", "Third text" };

        // Act
        var embeddings = await _embeddingService.GenerateEmbeddingsAsync(texts);

        // Assert
        Assert.NotNull(embeddings);
        Assert.Equal(3, embeddings.Count);
        Assert.All(embeddings, e => Assert.Equal(1536, e.Length));
    }

    [Fact]
    public async Task GenerateEmbeddingsAsync_EmptyList_ReturnsEmptyList()
    {
        // Arrange
        var texts = Array.Empty<string>();

        // Act
        var embeddings = await _embeddingService.GenerateEmbeddingsAsync(texts);

        // Assert
        Assert.NotNull(embeddings);
        Assert.Empty(embeddings);
    }

    [Fact]
    public async Task GenerateEmbeddingsAsync_ListWithEmptyString_ThrowsArgumentException()
    {
        // Arrange
        var texts = new[] { "Valid text", "", "Another valid text" };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _embeddingService.GenerateEmbeddingsAsync(texts));
    }

    [Fact]
    public async Task GenerateEmbeddingAsync_ReturnsNormalizedVector()
    {
        // Arrange
        var text = "Test text for normalization";

        // Act
        var embedding = await _embeddingService.GenerateEmbeddingAsync(text);

        // Assert - Verify the vector is normalized (magnitude approximately 1)
        var magnitude = Math.Sqrt(embedding.Sum(x => x * x));
        Assert.True(Math.Abs(magnitude - 1.0) < 0.001, $"Vector magnitude should be ~1.0, but was {magnitude}");
    }
}
