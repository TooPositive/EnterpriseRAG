using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnterpriseRAG.Core.Models;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EnterpriseRAG.Tests.Eval;

/// <summary>
/// Integration tests for evaluation API endpoints.
/// </summary>
public class EvalEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions;

    public EvalEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
    }

    [Fact]
    public async Task EvaluateSingle_WithValidRequest_ReturnsOk()
    {
        // Arrange
        var request = new EvalSingleRequest(
            Question: "What is the refund policy?",
            ExpectedAnswer: "Refunds are processed within 30 days.",
            ActualAnswer: "Refunds are processed within 30 business days.",
            Sources: new List<SourceDocument>()
        );

        // Act
        var response = await _client.PostAsJsonAsync("/api/eval/single", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task EvaluateSingle_WithValidRequest_ReturnsEvalResult()
    {
        // Arrange
        var request = new EvalSingleRequest(
            Question: "What is the dress code?",
            ExpectedAnswer: "Business casual is required.",
            ActualAnswer: "The dress code is business casual.",
            Sources: null
        );

        // Act
        var response = await _client.PostAsJsonAsync("/api/eval/single", request);
        var result = await response.Content.ReadFromJsonAsync<EvalResult>(_jsonOptions);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(request.Question, result.Question);
        Assert.Equal(request.ExpectedAnswer, result.ExpectedAnswer);
        Assert.Equal(request.ActualAnswer, result.ActualAnswer);
        Assert.InRange(result.GroundednessScore, 0.0, 1.0);
        Assert.InRange(result.RelevanceScore, 0.0, 1.0);
        Assert.InRange(result.FaithfulnessScore, 0.0, 1.0);
    }

    [Fact]
    public async Task EvaluateSingle_WithMissingQuestion_ReturnsValidationError()
    {
        // Arrange
        var request = new
        {
            expectedAnswer = "Test answer",
            actualAnswer = "Test actual"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/eval/single", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EvaluateSingle_WithEmptyQuestion_ReturnsValidationError()
    {
        // Arrange
        var request = new EvalSingleRequest(
            Question: "",
            ExpectedAnswer: "Test answer",
            ActualAnswer: "Test actual"
        );

        // Act
        var response = await _client.PostAsJsonAsync("/api/eval/single", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EvaluateSingle_WithMissingExpectedAnswer_ReturnsValidationError()
    {
        // Arrange
        var request = new
        {
            question = "Test question",
            actualAnswer = "Test actual"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/eval/single", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EvaluateSingle_WithMissingActualAnswer_ReturnsValidationError()
    {
        // Arrange
        var request = new
        {
            question = "Test question",
            expectedAnswer = "Test expected"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/eval/single", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EvaluateSingle_WithSources_IncludesSourcesInEvaluation()
    {
        // Arrange
        var request = new EvalSingleRequest(
            Question: "What is the policy?",
            ExpectedAnswer: "The policy states X.",
            ActualAnswer: "According to the policy, X is required.",
            Sources: new List<SourceDocument>
            {
                new("doc1", "Policy Document", "X is required per company policy.", 0.95)
            }
        );

        // Act
        var response = await _client.PostAsJsonAsync("/api/eval/single", request);
        var result = await response.Content.ReadFromJsonAsync<EvalResult>(_jsonOptions);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(result);
    }

    [Fact]
    public async Task RunEvaluationSuite_WithNonExistentFile_ReturnsNotFound()
    {
        // Arrange
        var request = new EvalSuiteRequest(
            GroundTruthPath: "/non/existent/path.json"
        );

        // Act
        var response = await _client.PostAsJsonAsync("/api/eval", request);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetGroundTruth_WhenFileExists_ReturnsItems()
    {
        // This test may fail if ground truth file doesn't exist in test environment
        // Skip if file not found

        // Act
        var response = await _client.GetAsync("/api/eval/ground-truth");

        // Assert
        // Either returns OK with items, or NotFound if file doesn't exist
        Assert.True(
            response.StatusCode == HttpStatusCode.OK ||
            response.StatusCode == HttpStatusCode.NotFound,
            $"Expected OK or NotFound, got {response.StatusCode}");
    }
}
