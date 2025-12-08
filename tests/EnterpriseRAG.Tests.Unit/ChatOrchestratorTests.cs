using EnterpriseRAG.AI.Plugins;
using EnterpriseRAG.AI.Services;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Moq;

namespace EnterpriseRAG.Tests.Unit;

public class ChatOrchestratorTests
{
    private readonly ChatOrchestrator _orchestrator;
    private readonly Mock<ILogger<ChatOrchestrator>> _loggerMock;
    private readonly Mock<IEmbeddingService> _embeddingServiceMock;
    private readonly RAGPlugin _ragPlugin;

    public ChatOrchestratorTests()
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

        // Cache settings
        var cacheSettings = new CacheSettings
        {
            Enabled = false, // Disable cache in tests by default
            SimilarityThreshold = 0.95
        };
        var cacheSettingsMock = Options.Create(cacheSettings);

        _loggerMock = new Mock<ILogger<ChatOrchestrator>>();

        // Create mocks for RAGPlugin dependencies
        _embeddingServiceMock = new Mock<IEmbeddingService>();
        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new float[1536]);

        var vectorRepositoryMock = new Mock<IVectorRepository>();
        vectorRepositoryMock
            .Setup(v => v.SearchSimilarAsync(It.IsAny<float[]>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SourceDocument>());

        var ragLoggerMock = new Mock<ILogger<RAGPlugin>>();

        _ragPlugin = new RAGPlugin(
            _embeddingServiceMock.Object,
            vectorRepositoryMock.Object,
            ragLoggerMock.Object);

        // Create mock plugins
        var emailServiceMock = new Mock<IEmailService>();
        var calendarServiceMock = new Mock<ICalendarService>();
        var searchServiceMock = new Mock<ISearchService>();
        var uiGeneratorMock = new Mock<IUIGenerator>();

        var emailPlugin = new EmailPlugin(
            emailServiceMock.Object,
            new Mock<ILogger<EmailPlugin>>().Object);

        var calendarPlugin = new CalendarPlugin(
            calendarServiceMock.Object,
            new Mock<ILogger<CalendarPlugin>>().Object);

        var searchPlugin = new SearchPlugin(
            searchServiceMock.Object,
            new Mock<ILogger<SearchPlugin>>().Object);

        var uiPlugin = new UIPlugin(
            uiGeneratorMock.Object,
            new Mock<ILogger<UIPlugin>>().Object);

        // Create an empty kernel for mock mode
        var kernel = Kernel.CreateBuilder().Build();

        _orchestrator = new ChatOrchestrator(
            kernel,
            _ragPlugin,
            emailPlugin,
            calendarPlugin,
            searchPlugin,
            uiPlugin,
            _embeddingServiceMock.Object,
            optionsMock,
            cacheSettingsMock,
            _loggerMock.Object,
            semanticCache: null);
    }

    [Fact]
    public async Task ChatAsync_ReturnsValidResponse()
    {
        // Arrange
        var request = new ChatRequest("Hello, world!");

        // Act
        var response = await _orchestrator.ChatAsync(request);

        // Assert
        Assert.NotNull(response);
        Assert.NotEmpty(response.ConversationId);
        Assert.Contains("Hello, world!", response.Message);
    }

    [Fact]
    public async Task ChatAsync_InMockMode_ReturnsEmptyMetrics()
    {
        // Arrange
        var request = new ChatRequest("Test message");

        // Act
        var response = await _orchestrator.ChatAsync(request);

        // Assert
        Assert.NotNull(response.Metrics);
        Assert.Equal(0, response.Metrics.TokensUsed);
        Assert.Equal(0m, response.Metrics.EstimatedCost);
        Assert.False(response.Metrics.CacheHit);
    }

    [Fact]
    public async Task ChatAsync_InMockMode_ContainsMockModeWarning()
    {
        // Arrange
        var request = new ChatRequest("Test message");

        // Act
        var response = await _orchestrator.ChatAsync(request);

        // Assert
        Assert.Contains("MOCK MODE", response.Message);
    }

    [Fact]
    public async Task ChatAsync_WithConversationId_UsesProvidedId()
    {
        // Arrange
        var conversationId = "test-conversation-123";
        var request = new ChatRequest("Test message", conversationId);

        // Act
        var response = await _orchestrator.ChatAsync(request);

        // Assert
        Assert.Equal(conversationId, response.ConversationId);
    }

    [Fact]
    public async Task ChatAsync_WithoutConversationId_GeneratesNewId()
    {
        // Arrange
        var request = new ChatRequest("Test message");

        // Act
        var response = await _orchestrator.ChatAsync(request);

        // Assert
        Assert.NotEmpty(response.ConversationId);
        Assert.True(Guid.TryParse(response.ConversationId, out _));
    }

    [Fact]
    public async Task ChatAsync_InMockMode_PerformsRAGSearch()
    {
        // Arrange
        var request = new ChatRequest("What is our refund policy?");

        // Act
        var response = await _orchestrator.ChatAsync(request);

        // Assert
        Assert.NotNull(response);
        Assert.Contains("RAG Search Results", response.Message);
    }
}
