using EnterpriseRAG.AI.Plugins;
using EnterpriseRAG.AI.Services;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Moq;

namespace EnterpriseRAG.Tests.Unit;

public class EvaluationServiceTests
{
    private readonly EvaluationService _evaluationService;
    private readonly Mock<IChatService> _chatServiceMock;
    private readonly Mock<ILogger<EvaluationService>> _loggerMock;

    public EvaluationServiceTests()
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

        _loggerMock = new Mock<ILogger<EvaluationService>>();
        _chatServiceMock = new Mock<IChatService>();

        // Setup chat service mock to return a mock response
        _chatServiceMock
            .Setup(c => c.ChatAsync(It.IsAny<ChatRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ChatRequest req, CancellationToken _) => new ChatResponse(
                ConversationId: Guid.NewGuid().ToString(),
                Message: $"Mock response to: {req.Message}",
                UI: null,
                Sources: new List<SourceDocument>
                {
                    new("doc1", "Test Document", "This is test content", 0.85)
                },
                Metrics: new ChatMetrics(100, 0.001m, false, 1, 50)
            ));

        // Create an empty kernel for mock mode
        var kernel = Kernel.CreateBuilder().Build();

        _evaluationService = new EvaluationService(
            kernel,
            _chatServiceMock.Object,
            optionsMock,
            _loggerMock.Object);
    }

    [Fact]
    public async Task EvaluateResponseAsync_InMockMode_ReturnsValidResult()
    {
        // Arrange
        var question = "What is the refund policy?";
        var expectedAnswer = "Refunds are processed within 30 days.";
        var actualAnswer = "Refunds are processed within 30 business days.";
        var sources = new List<SourceDocument>
        {
            new("doc1", "Refund Policy", "Refunds are processed within 30 days of request.", 0.9)
        };

        // Act
        var result = await _evaluationService.EvaluateResponseAsync(
            question, expectedAnswer, actualAnswer, sources);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(question, result.Question);
        Assert.Equal(expectedAnswer, result.ExpectedAnswer);
        Assert.Equal(actualAnswer, result.ActualAnswer);
        Assert.InRange(result.GroundednessScore, 0.0, 1.0);
        Assert.InRange(result.RelevanceScore, 0.0, 1.0);
        Assert.InRange(result.FaithfulnessScore, 0.0, 1.0);
    }

    [Fact]
    public async Task EvaluateResponseAsync_InMockMode_ReturnsPlausibleScores()
    {
        // Arrange
        var question = "What is the dress code?";
        var expectedAnswer = "Business casual is required.";
        var actualAnswer = "The dress code is business casual.";
        var sources = new List<SourceDocument>();

        // Act
        var result = await _evaluationService.EvaluateResponseAsync(
            question, expectedAnswer, actualAnswer, sources);

        // Assert - mock mode returns scores between 0.6 and 1.0
        Assert.True(result.GroundednessScore >= 0.6, $"Groundedness {result.GroundednessScore} should be >= 0.6");
        Assert.True(result.RelevanceScore >= 0.6, $"Relevance {result.RelevanceScore} should be >= 0.6");
        Assert.True(result.FaithfulnessScore >= 0.6, $"Faithfulness {result.FaithfulnessScore} should be >= 0.6");
    }

    [Fact]
    public async Task EvaluateResponseAsync_PassesWhenAllScoresAboveThreshold()
    {
        // Arrange
        var question = "Test question";
        var expectedAnswer = "Test expected";
        var actualAnswer = "Test actual";
        var sources = new List<SourceDocument>();

        // Act
        var result = await _evaluationService.EvaluateResponseAsync(
            question, expectedAnswer, actualAnswer, sources);

        // Assert - In mock mode, high scores should result in passing
        // Since mock mode generates scores 0.6-1.0, most should pass
        Assert.NotNull(result);
        // The pass status depends on whether all scores >= 0.7
        var expectedPassed = result.GroundednessScore >= 0.7 &&
                             result.RelevanceScore >= 0.7 &&
                             result.FaithfulnessScore >= 0.7;
        Assert.Equal(expectedPassed, result.Passed);
    }

    [Fact]
    public async Task RunEvaluationSuiteAsync_ReturnsCorrectSummary()
    {
        // Arrange
        var groundTruth = new List<GroundTruthItem>
        {
            new("Q001", "What is policy A?", "Policy A states...", null),
            new("Q002", "What is policy B?", "Policy B states...", null),
            new("Q003", "What is policy C?", "Policy C states...", null)
        };

        // Act
        var summary = await _evaluationService.RunEvaluationSuiteAsync(groundTruth);

        // Assert
        Assert.NotNull(summary);
        Assert.Equal(3, summary.TotalQuestions);
        Assert.Equal(summary.Passed + summary.Failed, summary.TotalQuestions);
        Assert.InRange(summary.PassRate, 0.0, 1.0);
        Assert.InRange(summary.AverageGroundedness, 0.0, 1.0);
        Assert.InRange(summary.AverageRelevance, 0.0, 1.0);
        Assert.InRange(summary.AverageFaithfulness, 0.0, 1.0);
        Assert.Equal(3, summary.Results.Count);
    }

    [Fact]
    public async Task RunEvaluationSuiteAsync_CallsChatServiceForEachQuestion()
    {
        // Arrange
        var groundTruth = new List<GroundTruthItem>
        {
            new("Q001", "Question 1", "Answer 1", null),
            new("Q002", "Question 2", "Answer 2", null)
        };

        // Act
        await _evaluationService.RunEvaluationSuiteAsync(groundTruth);

        // Assert
        _chatServiceMock.Verify(
            c => c.ChatAsync(It.IsAny<ChatRequest>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task RunEvaluationSuiteAsync_PreservesQuestionIds()
    {
        // Arrange
        var groundTruth = new List<GroundTruthItem>
        {
            new("TEST-001", "Test question", "Test answer", null)
        };

        // Act
        var summary = await _evaluationService.RunEvaluationSuiteAsync(groundTruth);

        // Assert
        Assert.Single(summary.Results);
        Assert.Equal("TEST-001", summary.Results[0].QuestionId);
    }

    [Fact]
    public async Task RunEvaluationSuiteAsync_RecordsDuration()
    {
        // Arrange
        var groundTruth = new List<GroundTruthItem>
        {
            new("Q001", "Question", "Answer", null)
        };

        // Act
        var summary = await _evaluationService.RunEvaluationSuiteAsync(groundTruth);

        // Assert
        Assert.True(summary.Duration.TotalMilliseconds > 0);
    }

    [Fact]
    public async Task RunEvaluationSuiteAsync_SetsRunAtTimestamp()
    {
        // Arrange
        var groundTruth = new List<GroundTruthItem>
        {
            new("Q001", "Question", "Answer", null)
        };
        var beforeRun = DateTime.UtcNow;

        // Act
        var summary = await _evaluationService.RunEvaluationSuiteAsync(groundTruth);

        // Assert
        Assert.True(summary.RunAt >= beforeRun);
        Assert.True(summary.RunAt <= DateTime.UtcNow);
    }

    [Fact]
    public async Task RunEvaluationSuiteAsync_CalculatesPassRateCorrectly()
    {
        // Arrange
        var groundTruth = new List<GroundTruthItem>
        {
            new("Q001", "Question 1", "Answer 1", null),
            new("Q002", "Question 2", "Answer 2", null),
            new("Q003", "Question 3", "Answer 3", null),
            new("Q004", "Question 4", "Answer 4", null)
        };

        // Act
        var summary = await _evaluationService.RunEvaluationSuiteAsync(groundTruth);

        // Assert
        var expectedPassRate = (double)summary.Passed / summary.TotalQuestions;
        Assert.Equal(expectedPassRate, summary.PassRate, 4); // 4 decimal precision
    }

    [Fact]
    public async Task RunEvaluationSuiteAsync_WithEmptyList_ReturnsEmptySummary()
    {
        // Arrange
        var groundTruth = new List<GroundTruthItem>();

        // Act
        var summary = await _evaluationService.RunEvaluationSuiteAsync(groundTruth);

        // Assert
        Assert.Equal(0, summary.TotalQuestions);
        Assert.Equal(0, summary.Passed);
        Assert.Equal(0, summary.Failed);
        Assert.Equal(0, summary.PassRate);
        Assert.Empty(summary.Results);
    }

    [Fact]
    public async Task EvaluateResponseAsync_WithEmptySources_ReturnsResult()
    {
        // Arrange
        var question = "Test question";
        var expectedAnswer = "Test expected";
        var actualAnswer = "Test actual";
        var sources = new List<SourceDocument>();

        // Act
        var result = await _evaluationService.EvaluateResponseAsync(
            question, expectedAnswer, actualAnswer, sources);

        // Assert
        Assert.NotNull(result);
        // Should still return valid scores even without sources
        Assert.InRange(result.GroundednessScore, 0.0, 1.0);
    }
}
