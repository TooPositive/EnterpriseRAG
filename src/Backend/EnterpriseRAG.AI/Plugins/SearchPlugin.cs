using System.ComponentModel;
using System.Text;
using EnterpriseRAG.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace EnterpriseRAG.AI.Plugins;

/// <summary>
/// Semantic Kernel plugin for web search operations.
/// Provides web search functionality to the AI assistant.
/// </summary>
public class SearchPlugin
{
    private readonly ISearchService _searchService;
    private readonly ILogger<SearchPlugin> _logger;

    public SearchPlugin(
        ISearchService searchService,
        ILogger<SearchPlugin> logger)
    {
        _searchService = searchService ?? throw new ArgumentNullException(nameof(searchService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Search the web for current information.
    /// Use this function when the user asks about current events, needs up-to-date information,
    /// or asks questions that require external knowledge beyond the internal documents.
    /// </summary>
    /// <param name="query">The search query.</param>
    /// <param name="maxResults">Maximum number of results to return (default: 5).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Formatted search results.</returns>
    [KernelFunction("search_web")]
    [Description("Search the web for current information. Use this when the user asks about current events, external information, or topics not covered in internal documents.")]
    public async Task<string> SearchWebAsync(
        [Description("The search query - be specific and include relevant keywords")] string query,
        [Description("Maximum number of results to return (default: 5, max: 10)")] int maxResults = 5,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return "Error: Search query is required.";
        }

        // Limit results to reasonable range
        maxResults = Math.Clamp(maxResults, 1, 10);

        _logger.LogInformation(
            "Search plugin executing web search for '{Query}' (max results: {MaxResults})",
            query,
            maxResults);

        try
        {
            var results = await _searchService.SearchAsync(query, maxResults, cancellationToken);

            if (results.Count == 0)
            {
                return $"No search results found for '{query}'.";
            }

            return FormatSearchResults(query, results);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing web search for '{Query}'", query);
            return $"Error performing web search: {ex.Message}";
        }
    }

    /// <summary>
    /// Search for technical documentation and resources.
    /// Use this when the user needs help with programming, frameworks, or technical topics.
    /// </summary>
    /// <param name="topic">The technical topic to search for.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Formatted search results focused on documentation.</returns>
    [KernelFunction("search_docs")]
    [Description("Search for technical documentation and learning resources. Use this when the user needs help with programming, frameworks, APIs, or technical topics.")]
    public async Task<string> SearchDocsAsync(
        [Description("The technical topic to search for (e.g., 'semantic kernel plugins', '.NET 8 minimal API')")] string topic,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(topic))
        {
            return "Error: Search topic is required.";
        }

        // Enhance query for documentation search
        var enhancedQuery = $"{topic} documentation tutorial guide";

        _logger.LogInformation(
            "Search plugin executing documentation search for '{Topic}'",
            topic);

        try
        {
            var results = await _searchService.SearchAsync(enhancedQuery, 5, cancellationToken);

            if (results.Count == 0)
            {
                return $"No documentation found for '{topic}'.";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"Documentation and resources for '{topic}':");
            sb.AppendLine();

            for (int i = 0; i < results.Count; i++)
            {
                var result = results[i];
                sb.AppendLine($"{i + 1}. **{result.Title}**");
                sb.AppendLine($"   URL: {result.Url}");
                sb.AppendLine($"   {result.Snippet}");
                sb.AppendLine();
            }

            return sb.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching documentation for '{Topic}'", topic);
            return $"Error searching documentation: {ex.Message}";
        }
    }

    private static string FormatSearchResults(string query, List<Core.Models.SearchResult> results)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Web search results for '{query}':");
        sb.AppendLine();

        for (int i = 0; i < results.Count; i++)
        {
            var result = results[i];
            sb.AppendLine($"{i + 1}. **{result.Title}**");
            sb.AppendLine($"   URL: {result.Url}");
            sb.AppendLine($"   {result.Snippet}");
            sb.AppendLine();
        }

        sb.AppendLine("---");
        sb.AppendLine("Note: These are web search results. Verify information from official sources when needed.");

        return sb.ToString();
    }
}
