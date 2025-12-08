using EnterpriseRAG.Core.Models;

namespace EnterpriseRAG.Core.Interfaces;

/// <summary>
/// Interface for web search operations.
/// </summary>
public interface ISearchService
{
    /// <summary>
    /// Search the web for the specified query.
    /// </summary>
    /// <param name="query">Search query.</param>
    /// <param name="maxResults">Maximum number of results to return (default: 5).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of search results.</returns>
    Task<List<SearchResult>> SearchAsync(
        string query,
        int maxResults = 5,
        CancellationToken cancellationToken = default);
}
