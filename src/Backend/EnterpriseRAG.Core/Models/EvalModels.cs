namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Result of evaluating a single question against RAG system.
/// </summary>
public record EvalResult(
    string QuestionId,
    string Question,
    string ExpectedAnswer,
    string ActualAnswer,
    double GroundednessScore,    // Does answer match retrieved docs?
    double RelevanceScore,       // Is answer relevant to question?
    double FaithfulnessScore,    // No hallucinations?
    bool Passed
);

/// <summary>
/// Summary of evaluation run across all test cases.
/// </summary>
public record EvalSummary(
    int TotalQuestions,
    int Passed,
    int Failed,
    double AverageGroundedness,
    double AverageRelevance,
    double AverageFaithfulness,
    double PassRate,
    List<EvalResult> Results,
    DateTime RunAt,
    TimeSpan Duration
);

/// <summary>
/// Request for running evaluation suite.
/// </summary>
public record EvalSuiteRequest(
    string? GroundTruthPath = null
);

/// <summary>
/// Request for evaluating a single response.
/// </summary>
public record EvalSingleRequest(
    string Question,
    string ExpectedAnswer,
    string ActualAnswer,
    List<SourceDocument>? Sources = null
);
