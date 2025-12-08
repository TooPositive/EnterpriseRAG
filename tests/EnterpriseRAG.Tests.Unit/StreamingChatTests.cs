using EnterpriseRAG.AI.Plugins;
using EnterpriseRAG.AI.Services;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Moq;

namespace EnterpriseRAG.Tests.Unit;

public class StreamingChatTests
{
    private readonly ChatOrchestrator _orchestrator;
    private readonly Mock<ILogger<ChatOrchestrator>> _loggerMock;

    public StreamingChatTests()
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

        var cacheSettings = new CacheSettings
        {
            Enabled = false,
            SimilarityThreshold = 0.95
        };
        var cacheSettingsMock = Options.Create(cacheSettings);

        _loggerMock = new Mock<ILogger<ChatOrchestrator>>();

        // Create mocks for dependencies
        var embeddingServiceMock = new Mock<IEmbeddingService>();
        embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new float[1536]);

        var vectorRepositoryMock = new Mock<IVectorRepository>();
        vectorRepositoryMock
            .Setup(v => v.SearchSimilarAsync(It.IsAny<float[]>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SourceDocument>());

        var ragPlugin = new RAGPlugin(
            embeddingServiceMock.Object,
            vectorRepositoryMock.Object,
            new Mock<ILogger<RAGPlugin>>().Object);

        var emailPlugin = new EmailPlugin(
            new Mock<IEmailService>().Object,
            new Mock<ILogger<EmailPlugin>>().Object);

        var calendarPlugin = new CalendarPlugin(
            new Mock<ICalendarService>().Object,
            new Mock<ILogger<CalendarPlugin>>().Object);

        var searchPlugin = new SearchPlugin(
            new Mock<ISearchService>().Object,
            new Mock<ILogger<SearchPlugin>>().Object);

        var uiPlugin = new UIPlugin(
            new Mock<IUIGenerator>().Object,
            new Mock<ILogger<UIPlugin>>().Object);

        var kernel = Kernel.CreateBuilder().Build();

        _orchestrator = new ChatOrchestrator(
            kernel,
            ragPlugin,
            emailPlugin,
            calendarPlugin,
            searchPlugin,
            uiPlugin,
            embeddingServiceMock.Object,
            optionsMock,
            cacheSettingsMock,
            _loggerMock.Object,
            semanticCache: null);
    }

    [Fact]
    public async Task StreamChatAsync_InMockMode_YieldsMultipleTokens()
    {
        // Arrange
        var request = new ChatRequest("Hello, world!");
        var tokens = new List<StreamToken>();

        // Act
        await foreach (var token in _orchestrator.StreamChatAsync(request))
        {
            tokens.Add(token);
        }

        // Assert
        Assert.True(tokens.Count > 1, "Should yield multiple tokens");
    }

    [Fact]
    public async Task StreamChatAsync_InMockMode_EndsWithCompleteToken()
    {
        // Arrange
        var request = new ChatRequest("Test message");
        var tokens = new List<StreamToken>();

        // Act
        await foreach (var token in _orchestrator.StreamChatAsync(request))
        {
            tokens.Add(token);
        }

        // Assert
        var lastToken = tokens.Last();
        Assert.True(lastToken.IsComplete);
        Assert.NotNull(lastToken.FinalResponse);
    }

    [Fact]
    public async Task StreamChatAsync_InMockMode_FinalResponseHasMetrics()
    {
        // Arrange
        var request = new ChatRequest("Test message");
        StreamToken? finalToken = null;

        // Act
        await foreach (var token in _orchestrator.StreamChatAsync(request))
        {
            if (token.IsComplete)
            {
                finalToken = token;
            }
        }

        // Assert
        Assert.NotNull(finalToken);
        Assert.NotNull(finalToken.FinalResponse);
        Assert.NotNull(finalToken.FinalResponse.Metrics);
        Assert.True(finalToken.FinalResponse.Metrics.LatencyMs > 0);
    }

    [Fact]
    public async Task StreamChatAsync_InMockMode_ContainsMockModeMessage()
    {
        // Arrange
        var request = new ChatRequest("Test message");
        var allTokens = new List<string>();

        // Act
        await foreach (var token in _orchestrator.StreamChatAsync(request))
        {
            if (!string.IsNullOrEmpty(token.Token))
            {
                allTokens.Add(token.Token);
            }
        }

        // Assert
        var fullMessage = string.Join("", allTokens);
        Assert.Contains("MOCK MODE", fullMessage);
    }

    [Fact]
    public async Task StreamChatAsync_WithConversationId_UsesProvidedId()
    {
        // Arrange
        var conversationId = "stream-test-123";
        var request = new ChatRequest("Test", conversationId);
        StreamToken? finalToken = null;

        // Act
        await foreach (var token in _orchestrator.StreamChatAsync(request))
        {
            if (token.IsComplete)
            {
                finalToken = token;
            }
        }

        // Assert
        Assert.NotNull(finalToken?.FinalResponse);
        Assert.Equal(conversationId, finalToken.FinalResponse.ConversationId);
    }

    [Fact]
    public async Task StreamChatAsync_WithoutConversationId_GeneratesNewId()
    {
        // Arrange
        var request = new ChatRequest("Test");
        StreamToken? finalToken = null;

        // Act
        await foreach (var token in _orchestrator.StreamChatAsync(request))
        {
            if (token.IsComplete)
            {
                finalToken = token;
            }
        }

        // Assert
        Assert.NotNull(finalToken?.FinalResponse);
        Assert.NotEmpty(finalToken.FinalResponse.ConversationId);
        Assert.True(Guid.TryParse(finalToken.FinalResponse.ConversationId, out _));
    }

    [Fact]
    public async Task StreamChatAsync_InMockMode_PerformsRAGSearch()
    {
        // Arrange
        var request = new ChatRequest("What is our refund policy?");
        var allTokens = new List<string>();

        // Act
        await foreach (var token in _orchestrator.StreamChatAsync(request))
        {
            if (!string.IsNullOrEmpty(token.Token))
            {
                allTokens.Add(token.Token);
            }
        }

        // Assert
        var fullMessage = string.Join("", allTokens);
        Assert.Contains("RAG Search Results", fullMessage);
    }

    [Fact]
    public async Task StreamChatAsync_IntermediateTokens_AreNotComplete()
    {
        // Arrange
        var request = new ChatRequest("Test message");
        var intermediateTokens = new List<StreamToken>();

        // Act
        await foreach (var token in _orchestrator.StreamChatAsync(request))
        {
            if (!token.IsComplete)
            {
                intermediateTokens.Add(token);
            }
        }

        // Assert
        Assert.True(intermediateTokens.Count > 0, "Should have intermediate tokens");
        Assert.All(intermediateTokens, t =>
        {
            Assert.False(t.IsComplete);
            Assert.Null(t.FinalResponse);
        });
    }

    [Fact]
    public async Task StreamChatAsync_CancellationToken_StopsStreaming()
    {
        // Arrange
        var request = new ChatRequest("Test message");
        var cts = new CancellationTokenSource();
        var tokenCount = 0;

        // Act
        await foreach (var token in _orchestrator.StreamChatAsync(request, cts.Token))
        {
            tokenCount++;
            if (tokenCount >= 3)
            {
                cts.Cancel();
                break;
            }
        }

        // Assert
        Assert.Equal(3, tokenCount);
    }
}
