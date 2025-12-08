using System.Text.Json.Serialization;

namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Represents a single ground truth test case for RAG evaluation.
/// </summary>
public record GroundTruthItem(
    [property: JsonPropertyName("questionId")] string QuestionId,
    [property: JsonPropertyName("question")] string Question,
    [property: JsonPropertyName("expectedAnswer")] string ExpectedAnswer,
    [property: JsonPropertyName("requiredSources")] List<string>? RequiredSources = null
);

/// <summary>
/// Container for ground truth file schema.
/// </summary>
public record GroundTruthFile(
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("items")] List<GroundTruthItem> Items
);
