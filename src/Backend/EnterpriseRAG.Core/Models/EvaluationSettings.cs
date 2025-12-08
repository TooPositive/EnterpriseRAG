namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Configuration settings for the evaluation engine.
/// </summary>
public class EvaluationSettings
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Evaluation";

    /// <summary>
    /// Path to the ground truth JSON file (relative to content root or absolute).
    /// </summary>
    public string GroundTruthPath { get; set; } = "data/eval/ground-truth.json";

    /// <summary>
    /// Minimum score threshold for a response to pass evaluation.
    /// </summary>
    public double PassThreshold { get; set; } = 0.7;
}
