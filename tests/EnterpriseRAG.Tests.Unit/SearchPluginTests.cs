using EnterpriseRAG.AI.Plugins;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseRAG.Tests.Unit;

public class SearchPluginTests
{
    private readonly Mock<ISearchService> _searchServiceMock;
    private readonly Mock<ILogger<SearchPlugin>> _loggerMock;
    private readonly SearchPlugin _plugin;

    public SearchPluginTests()
    {
        _searchServiceMock = new Mock<ISearchService>();
        _loggerMock = new Mock<ILogger<SearchPlugin>>();

        _plugin = new SearchPlugin(
            _searchServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task SearchWebAsync_WithEmptyQuery_ReturnsError()
    {
        // Arrange
        var query = "";

        // Act
        var result = await _plugin.SearchWebAsync(query);

        // Assert
        Assert.Contains("Search query is required", result);
    }

    [Fact]
    public async Task SearchWebAsync_WithWhitespaceQuery_ReturnsError()
    {
        // Arrange
        var query = "   ";

        // Act
        var result = await _plugin.SearchWebAsync(query);

        // Assert
        Assert.Contains("Search query is required", result);
    }

    [Fact]
    public async Task SearchWebAsync_WithValidQuery_CallsSearchService()
    {
        // Arrange
        var query = "semantic kernel plugins";

        _searchServiceMock
            .Setup(s => s.SearchAsync(query, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SearchResult>());

        // Act
        await _plugin.SearchWebAsync(query);

        // Assert
        _searchServiceMock.Verify(
            s => s.SearchAsync(query, 5, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SearchWebAsync_WithCustomMaxResults_UsesCorrectLimit()
    {
        // Arrange
        var query = "dotnet";
        var maxResults = 3;

        _searchServiceMock
            .Setup(s => s.SearchAsync(query, maxResults, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SearchResult>());

        // Act
        await _plugin.SearchWebAsync(query, maxResults);

        // Assert
        _searchServiceMock.Verify(
            s => s.SearchAsync(query, maxResults, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SearchWebAsync_WithMaxResultsAboveLimit_ClampsToMax()
    {
        // Arrange
        var query = "angular";

        _searchServiceMock
            .Setup(s => s.SearchAsync(query, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SearchResult>());

        // Act
        await _plugin.SearchWebAsync(query, 50); // Should be clamped to 10

        // Assert
        _searchServiceMock.Verify(
            s => s.SearchAsync(query, 10, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SearchWebAsync_WithNoResults_ReturnsNoResultsMessage()
    {
        // Arrange
        var query = "completely random query xyz123";

        _searchServiceMock
            .Setup(s => s.SearchAsync(query, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SearchResult>());

        // Act
        var result = await _plugin.SearchWebAsync(query);

        // Assert
        Assert.Contains("No search results found", result);
    }

    [Fact]
    public async Task SearchWebAsync_WithResults_ReturnsFormattedResults()
    {
        // Arrange
        var query = "dotnet";
        var searchResults = new List<SearchResult>
        {
            new SearchResult(
                Title: ".NET | Free. Cross-platform. Open Source.",
                Url: "https://dotnet.microsoft.com/",
                Snippet: "Free. Cross-platform. Open source."),
            new SearchResult(
                Title: ".NET 8 - What's New",
                Url: "https://learn.microsoft.com/",
                Snippet: ".NET 8 is the latest LTS release.")
        };

        _searchServiceMock
            .Setup(s => s.SearchAsync(query, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(searchResults);

        // Act
        var result = await _plugin.SearchWebAsync(query);

        // Assert
        Assert.Contains(".NET | Free. Cross-platform. Open Source.", result);
        Assert.Contains(".NET 8 - What's New", result);
        Assert.Contains("https://dotnet.microsoft.com/", result);
        Assert.Contains("https://learn.microsoft.com/", result);
    }

    [Fact]
    public async Task SearchWebAsync_OnException_ReturnsErrorMessage()
    {
        // Arrange
        var query = "test";

        _searchServiceMock
            .Setup(s => s.SearchAsync(query, 5, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Network error"));

        // Act
        var result = await _plugin.SearchWebAsync(query);

        // Assert
        Assert.Contains("Error performing web search", result);
        Assert.Contains("Network error", result);
    }

    [Fact]
    public async Task SearchDocsAsync_WithEmptyTopic_ReturnsError()
    {
        // Arrange
        var topic = "";

        // Act
        var result = await _plugin.SearchDocsAsync(topic);

        // Assert
        Assert.Contains("Search topic is required", result);
    }

    [Fact]
    public async Task SearchDocsAsync_WithValidTopic_EnhancesQuery()
    {
        // Arrange
        var topic = "semantic kernel";

        _searchServiceMock
            .Setup(s => s.SearchAsync(
                It.Is<string>(q => q.Contains("semantic kernel") && q.Contains("documentation")),
                5,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SearchResult>());

        // Act
        await _plugin.SearchDocsAsync(topic);

        // Assert
        _searchServiceMock.Verify(
            s => s.SearchAsync(
                It.Is<string>(q => q.Contains("documentation") && q.Contains("tutorial") && q.Contains("guide")),
                5,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SearchDocsAsync_WithResults_ReturnsFormattedDocumentation()
    {
        // Arrange
        var topic = "semantic kernel";
        var results = new List<SearchResult>
        {
            new SearchResult(
                Title: "Semantic Kernel Overview",
                Url: "https://learn.microsoft.com/semantic-kernel",
                Snippet: "Learn about Semantic Kernel SDK")
        };

        _searchServiceMock
            .Setup(s => s.SearchAsync(It.IsAny<string>(), 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(results);

        // Act
        var result = await _plugin.SearchDocsAsync(topic);

        // Assert
        Assert.Contains("Documentation and resources", result);
        Assert.Contains("Semantic Kernel Overview", result);
        Assert.Contains("https://learn.microsoft.com/semantic-kernel", result);
    }

    [Fact]
    public async Task SearchDocsAsync_WithNoResults_ReturnsNoDocumentationMessage()
    {
        // Arrange
        var topic = "nonexistent framework xyz";

        _searchServiceMock
            .Setup(s => s.SearchAsync(It.IsAny<string>(), 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SearchResult>());

        // Act
        var result = await _plugin.SearchDocsAsync(topic);

        // Assert
        Assert.Contains("No documentation found", result);
    }

    [Fact]
    public void Constructor_WithNullSearchService_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new SearchPlugin(null!, _loggerMock.Object));
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new SearchPlugin(_searchServiceMock.Object, null!));
    }
}
