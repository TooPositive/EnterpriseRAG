using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace EnterpriseRAG.AI.Services;

/// <summary>
/// Evaluation service using LLM-as-judge pattern for RAG quality assessment.
/// </summary>
public partial class EvaluationService : IEvaluationService
{
    private readonly Kernel _kernel;
    private readonly IChatCompletionService? _chatCompletion;
    private readonly IChatService _chatService;
    private readonly AzureAISettings _settings;
    private readonly ILogger<EvaluationService> _logger;
    private readonly bool _isMockMode;

    // Passing threshold for all metrics
    private const double PassingThreshold = 0.7;

    /// <summary>
    /// Prompt for evaluating groundedness (how well answer matches sources).
    /// </summary>
    private const string GroundednessPrompt = """
        You are an expert evaluator assessing how well an answer is grounded in the provided source documents.

        ## Task
        Score how well the answer is supported by the source documents on a scale from 0.0 to 1.0.

        ## Scoring Guidelines
        - 1.0: All claims in the answer are directly supported by the sources
        - 0.8-0.9: Most claims are supported, with minor unsupported details
        - 0.5-0.7: Some claims are supported, but significant portions lack source backing
        - 0.2-0.4: Few claims are supported by sources
        - 0.0-0.1: Answer has no connection to the provided sources

        ## Sources
        {0}

        ## Answer to Evaluate
        {1}

        ## Response Format
        Respond with ONLY a JSON object in this exact format:
        {{"score": <number between 0.0 and 1.0>, "reasoning": "<brief explanation>"}}
        """;

    /// <summary>
    /// Prompt for evaluating relevance (how relevant answer is to question).
    /// </summary>
    private const string RelevancePrompt = """
        You are an expert evaluator assessing how relevant an answer is to the question asked.

        ## Task
        Score how well the answer addresses the question on a scale from 0.0 to 1.0.

        ## Scoring Guidelines
        - 1.0: Answer directly and completely addresses the question
        - 0.8-0.9: Answer addresses the main question with minor gaps
        - 0.5-0.7: Answer partially addresses the question but misses key aspects
        - 0.2-0.4: Answer is tangentially related but doesn't address the core question
        - 0.0-0.1: Answer is completely off-topic or irrelevant

        ## Question
        {0}

        ## Answer to Evaluate
        {1}

        ## Response Format
        Respond with ONLY a JSON object in this exact format:
        {{"score": <number between 0.0 and 1.0>, "reasoning": "<brief explanation>"}}
        """;

    /// <summary>
    /// Prompt for evaluating faithfulness (no hallucinations).
    /// </summary>
    private const string FaithfulnessPrompt = """
        You are an expert evaluator identifying hallucinations in AI-generated answers.

        ## Task
        Score the faithfulness of the answer - whether all claims can be verified against the sources.
        A faithful answer contains no made-up facts or hallucinations.

        ## Scoring Guidelines
        - 1.0: All factual claims are verifiable from sources; no hallucinations
        - 0.8-0.9: Minor unverifiable details that don't affect the core answer
        - 0.5-0.7: Some claims cannot be verified; moderate hallucination risk
        - 0.2-0.4: Significant hallucinations or made-up facts
        - 0.0-0.1: Mostly fabricated or contains dangerous misinformation

        ## Sources
        {0}

        ## Answer to Evaluate
        {1}

        ## Response Format
        Respond with ONLY a JSON object in this exact format:
        {{"score": <number between 0.0 and 1.0>, "reasoning": "<brief explanation>"}}
        """;

    public EvaluationService(
        Kernel kernel,
        IChatService chatService,
        IOptions<AzureAISettings> settings,
        ILogger<EvaluationService> logger)
    {
        _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
        _chatService = chatService ?? throw new ArgumentNullException(nameof(chatService));
        _settings = settings.Value;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _isMockMode = !_settings.IsConfigured;

        if (_isMockMode)
        {
            _logger.LogWarning("EvaluationService running in MOCK mode - Azure AI not configured");
            _chatCompletion = null;
        }
        else
        {
            _chatCompletion = kernel.GetRequiredService<IChatCompletionService>();
        }
    }

    /// <summary>
    /// Evaluate a single RAG response.
    /// </summary>
    public async Task<EvalResult> EvaluateResponseAsync(
        string question,
        string expectedAnswer,
        string actualAnswer,
        List<SourceDocument> sources,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Evaluating response for question: {Question}", question);

        if (_isMockMode)
        {
            return CreateMockEvalResult(question, expectedAnswer, actualAnswer);
        }

        try
        {
            var sourcesText = FormatSources(sources);

            // Run all three evaluations in parallel for efficiency
            var groundednessTask = EvaluateMetricAsync(
                string.Format(GroundednessPrompt, sourcesText, actualAnswer),
                cancellationToken);

            var relevanceTask = EvaluateMetricAsync(
                string.Format(RelevancePrompt, question, actualAnswer),
                cancellationToken);

            var faithfulnessTask = EvaluateMetricAsync(
                string.Format(FaithfulnessPrompt, sourcesText, actualAnswer),
                cancellationToken);

            await Task.WhenAll(groundednessTask, relevanceTask, faithfulnessTask);

            var groundedness = await groundednessTask;
            var relevance = await relevanceTask;
            var faithfulness = await faithfulnessTask;

            var passed = groundedness >= PassingThreshold &&
                         relevance >= PassingThreshold &&
                         faithfulness >= PassingThreshold;

            _logger.LogInformation(
                "Evaluation complete. Groundedness: {Groundedness:F2}, Relevance: {Relevance:F2}, Faithfulness: {Faithfulness:F2}, Passed: {Passed}",
                groundedness, relevance, faithfulness, passed);

            return new EvalResult(
                QuestionId: Guid.NewGuid().ToString(),
                Question: question,
                ExpectedAnswer: expectedAnswer,
                ActualAnswer: actualAnswer,
                GroundednessScore: groundedness,
                RelevanceScore: relevance,
                FaithfulnessScore: faithfulness,
                Passed: passed
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error evaluating response for question: {Question}", question);
            throw;
        }
    }

    /// <summary>
    /// Run evaluation suite against all ground truth test cases.
    /// </summary>
    public async Task<EvalSummary> RunEvaluationSuiteAsync(
        List<GroundTruthItem> groundTruth,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting evaluation suite with {Count} test cases", groundTruth.Count);

        var stopwatch = Stopwatch.StartNew();
        var results = new List<EvalResult>();

        foreach (var item in groundTruth)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                // Get actual answer from RAG system
                var chatResponse = await _chatService.ChatAsync(
                    new ChatRequest(item.Question),
                    cancellationToken);

                // Evaluate the response
                var evalResult = await EvaluateResponseAsync(
                    item.Question,
                    item.ExpectedAnswer,
                    chatResponse.Message,
                    chatResponse.Sources,
                    cancellationToken);

                // Create result with the correct question ID
                results.Add(evalResult with { QuestionId = item.QuestionId });

                _logger.LogDebug(
                    "Evaluated question {QuestionId}: Passed={Passed}",
                    item.QuestionId, evalResult.Passed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error evaluating question {QuestionId}", item.QuestionId);

                // Add failed result for this question
                results.Add(new EvalResult(
                    QuestionId: item.QuestionId,
                    Question: item.Question,
                    ExpectedAnswer: item.ExpectedAnswer,
                    ActualAnswer: $"[ERROR: {ex.Message}]",
                    GroundednessScore: 0,
                    RelevanceScore: 0,
                    FaithfulnessScore: 0,
                    Passed: false
                ));
            }
        }

        stopwatch.Stop();

        var passed = results.Count(r => r.Passed);
        var failed = results.Count - passed;
        var passRate = results.Count > 0 ? (double)passed / results.Count : 0;

        var summary = new EvalSummary(
            TotalQuestions: results.Count,
            Passed: passed,
            Failed: failed,
            AverageGroundedness: results.Count > 0 ? results.Average(r => r.GroundednessScore) : 0,
            AverageRelevance: results.Count > 0 ? results.Average(r => r.RelevanceScore) : 0,
            AverageFaithfulness: results.Count > 0 ? results.Average(r => r.FaithfulnessScore) : 0,
            PassRate: passRate,
            Results: results,
            RunAt: DateTime.UtcNow,
            Duration: stopwatch.Elapsed
        );

        _logger.LogInformation(
            "Evaluation suite completed. Total: {Total}, Passed: {Passed}, Failed: {Failed}, PassRate: {PassRate:P1}, Duration: {Duration}",
            summary.TotalQuestions, summary.Passed, summary.Failed, summary.PassRate, summary.Duration);

        return summary;
    }

    /// <summary>
    /// Evaluate a single metric using LLM.
    /// </summary>
    private async Task<double> EvaluateMetricAsync(string prompt, CancellationToken cancellationToken)
    {
        var chatHistory = new ChatHistory();
        chatHistory.AddUserMessage(prompt);

        var result = await _chatCompletion!.GetChatMessageContentAsync(
            chatHistory,
            kernel: _kernel,
            cancellationToken: cancellationToken);

        var responseText = result.Content ?? string.Empty;

        // Parse the JSON response to extract the score
        return ParseScoreFromResponse(responseText);
    }

    /// <summary>
    /// Parse score from LLM JSON response.
    /// </summary>
    private double ParseScoreFromResponse(string response)
    {
        try
        {
            // Try to extract JSON from the response
            var jsonMatch = JsonObjectRegex().Match(response);
            if (jsonMatch.Success)
            {
                var jsonText = jsonMatch.Value;
                using var doc = JsonDocument.Parse(jsonText);

                if (doc.RootElement.TryGetProperty("score", out var scoreElement))
                {
                    var score = scoreElement.GetDouble();
                    // Clamp to valid range
                    return Math.Clamp(score, 0.0, 1.0);
                }
            }

            // Fallback: try to find a decimal number in the response
            var numberMatch = DecimalNumberRegex().Match(response);
            if (numberMatch.Success && double.TryParse(numberMatch.Value, out var fallbackScore))
            {
                return Math.Clamp(fallbackScore, 0.0, 1.0);
            }

            _logger.LogWarning("Could not parse score from response: {Response}", response);
            return 0.5; // Default to middle score if parsing fails
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error parsing score from response: {Response}", response);
            return 0.5;
        }
    }

    /// <summary>
    /// Create mock evaluation result for testing without LLM.
    /// </summary>
    private static EvalResult CreateMockEvalResult(string question, string expectedAnswer, string actualAnswer)
    {
        // Generate plausible random scores for mock mode
        var random = new Random(question.GetHashCode());

        var groundedness = 0.6 + (random.NextDouble() * 0.4); // 0.6-1.0
        var relevance = 0.6 + (random.NextDouble() * 0.4);     // 0.6-1.0
        var faithfulness = 0.6 + (random.NextDouble() * 0.4);  // 0.6-1.0

        var passed = groundedness >= PassingThreshold &&
                     relevance >= PassingThreshold &&
                     faithfulness >= PassingThreshold;

        return new EvalResult(
            QuestionId: Guid.NewGuid().ToString(),
            Question: question,
            ExpectedAnswer: expectedAnswer,
            ActualAnswer: actualAnswer,
            GroundednessScore: Math.Round(groundedness, 2),
            RelevanceScore: Math.Round(relevance, 2),
            FaithfulnessScore: Math.Round(faithfulness, 2),
            Passed: passed
        );
    }

    /// <summary>
    /// Format source documents for inclusion in evaluation prompts.
    /// </summary>
    private static string FormatSources(List<SourceDocument>? sources)
    {
        if (sources == null || sources.Count == 0)
        {
            return "[No sources provided]";
        }

        var sb = new StringBuilder();
        for (int i = 0; i < sources.Count; i++)
        {
            var source = sources[i];
            sb.AppendLine($"Source {i + 1}: {source.Title}");
            sb.AppendLine(source.Snippet);
            sb.AppendLine();
        }

        return sb.ToString();
    }

    [GeneratedRegex(@"\{[^{}]*""score""[^{}]*\}", RegexOptions.Singleline)]
    private static partial Regex JsonObjectRegex();

    [GeneratedRegex(@"0\.\d+|1\.0|1")]
    private static partial Regex DecimalNumberRegex();
}
