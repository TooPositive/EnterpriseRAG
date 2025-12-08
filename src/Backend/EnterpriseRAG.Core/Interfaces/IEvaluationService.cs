using EnterpriseRAG.Core.Models;

namespace EnterpriseRAG.Core.Interfaces;

/// <summary>
/// Service for evaluating RAG response quality using LLM-as-judge pattern.
/// </summary>
public interface IEvaluationService
{
    /// <summary>
    /// Evaluate a single RAG response against expected answer.
    /// </summary>
    /// <param name="question">The original question asked.</param>
    /// <param name="expectedAnswer">The expected/ground truth answer.</param>
    /// <param name="actualAnswer">The actual answer from RAG system.</param>
    /// <param name="sources">The source documents retrieved by RAG.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Evaluation result with scores for groundedness, relevance, and faithfulness.</returns>
    Task<EvalResult> EvaluateResponseAsync(
        string question,
        string expectedAnswer,
        string actualAnswer,
        List<SourceDocument> sources,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Run evaluation suite against all ground truth test cases.
    /// </summary>
    /// <param name="groundTruth">List of ground truth test cases.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Summary of evaluation results across all test cases.</returns>
    Task<EvalSummary> RunEvaluationSuiteAsync(
        List<GroundTruthItem> groundTruth,
        CancellationToken cancellationToken = default);
}
