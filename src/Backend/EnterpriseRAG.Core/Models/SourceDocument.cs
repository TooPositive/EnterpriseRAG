namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Represents a document retrieved from RAG pipeline.
/// </summary>
public record SourceDocument(
    string Id,
    string Title,
    string Snippet,
    double RelevanceScore
);
