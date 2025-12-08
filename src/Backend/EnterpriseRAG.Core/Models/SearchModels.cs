namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Represents a web search result.
/// </summary>
public record SearchResult(
    string Title,
    string Url,
    string Snippet
);
