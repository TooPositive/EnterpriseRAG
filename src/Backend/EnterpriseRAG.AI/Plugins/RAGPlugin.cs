using System.ComponentModel;
using System.Text;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace EnterpriseRAG.AI.Plugins;

/// <summary>
/// Semantic Kernel plugin for RAG (Retrieval-Augmented Generation).
/// Provides document search functionality to the AI assistant.
///
/// <para><b>RAG Retrieval Configuration Design Decisions:</b></para>
///
/// <para><b>1. Relevance Threshold: 0.4 (for text-embedding-3-small)</b></para>
/// <para>
/// IMPORTANT: text-embedding-3-small produces significantly LOWER cosine similarity
/// scores compared to older ada-002 model. This is expected behavior, not a quality issue.
/// </para>
/// <para>Score Mapping Between Models:</para>
/// <list type="bullet">
///   <item>text-embedding-ada-002: 0.75-0.85 = good match, threshold typically 0.75</item>
///   <item>text-embedding-3-small: 0.35-0.55 = good match, threshold typically 0.3-0.5</item>
/// </list>
/// <para>
/// A query that scored 0.79 with ada-002 may only score 0.33-0.40 with text-embedding-3-small.
/// Despite lower absolute scores, text-embedding-3-small provides better semantic matching quality.
/// Our 0.4 threshold aligns with Microsoft Kernel Memory recommendations (0.5 for embedding-3 vs 0.75 for ada).
/// </para>
/// <para>References:</para>
/// <list type="bullet">
///   <item>OpenAI Community: "Reduced Cosine Similarity with text-embedding-3-small vs ada-002"</item>
///   <item>Microsoft Kernel Memory Issue #372: Model-specific threshold adjustments</item>
///   <item>S-Anand: "Embeddings Similarity Threshold" empirical analysis</item>
/// </list>
///
/// <para><b>2. TopK: 5 results</b></para>
/// <para>
/// Returns top 5 most relevant chunks for context. This balances:
/// - Providing enough context for comprehensive answers
/// - Avoiding context dilution with marginally relevant results
/// - Staying within LLM context window limits
/// </para>
///
/// <para><b>3. Expected Score Ranges:</b></para>
/// <list type="bullet">
///   <item>0.50+ = Excellent match (equivalent to ~0.80+ with ada-002)</item>
///   <item>0.40-0.50 = Good match, relevant content</item>
///   <item>0.30-0.40 = Marginal match, may be tangentially relevant</item>
///   <item>&lt;0.30 = Poor match, likely not relevant</item>
/// </list>
/// </summary>
public class RAGPlugin
{
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorRepository _vectorRepository;
    private readonly ILogger<RAGPlugin> _logger;

    /// <summary>
    /// Number of top results to retrieve from vector search.
    /// 5 provides good context coverage without overwhelming the LLM.
    /// </summary>
    private const int DefaultTopK = 5;

    /// <summary>
    /// Minimum cosine similarity score for a document to be considered relevant.
    ///
    /// CRITICAL: This threshold is calibrated for text-embedding-3-small model.
    /// Do NOT use ada-002 thresholds (0.7-0.8) - they will filter out all results.
    ///
    /// text-embedding-3-small typical scores:
    /// - 0.50+ = Excellent (equivalent to ~0.80 with ada-002)
    /// - 0.40-0.50 = Good match
    /// - 0.30-0.40 = Marginal
    /// - &lt;0.30 = Not relevant
    /// </summary>
    private const double DefaultThreshold = 0.4;

    // Store the last retrieved sources for use in chat response
    private List<SourceDocument> _lastRetrievedSources = new();

    public RAGPlugin(
        IEmbeddingService embeddingService,
        IVectorRepository vectorRepository,
        ILogger<RAGPlugin> logger)
    {
        _embeddingService = embeddingService ?? throw new ArgumentNullException(nameof(embeddingService));
        _vectorRepository = vectorRepository ?? throw new ArgumentNullException(nameof(vectorRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets the sources retrieved in the last search operation.
    /// </summary>
    public IReadOnlyList<SourceDocument> LastRetrievedSources => _lastRetrievedSources.AsReadOnly();

    /// <summary>
    /// Clears the last retrieved sources.
    /// </summary>
    public void ClearLastRetrievedSources()
    {
        _lastRetrievedSources.Clear();
    }

    /// <summary>
    /// Search internal documents for relevant information based on a query.
    /// Use this function when you need to find information from the company's internal documents,
    /// policies, contracts, or knowledge base.
    /// </summary>
    /// <param name="query">The search query describing what information you're looking for.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Relevant context from documents, or a message indicating no results found.</returns>
    [KernelFunction("search_documents")]
    [Description("Search internal documents for relevant information based on a query. Use this when answering questions about company policies, contracts, procedures, or any internal documentation.")]
    public async Task<string> SearchDocumentsAsync(
        [Description("The search query describing what information you're looking for")] string query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return "No search query provided.";
        }

        _logger.LogInformation("RAG search initiated. Query: {Query}", query);

        try
        {
            // Generate embedding for the query
            var queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(query, cancellationToken);

            // Search for similar documents
            var results = await _vectorRepository.SearchSimilarAsync(
                queryEmbedding,
                DefaultTopK,
                cancellationToken);

            // Filter by relevance threshold
            var relevantResults = results
                .Where(r => r.RelevanceScore >= DefaultThreshold)
                .ToList();

            _logger.LogInformation(
                "RAG search completed. Found {TotalCount} results, {RelevantCount} above threshold {Threshold}",
                results.Count, relevantResults.Count, DefaultThreshold);

            // Store sources for later retrieval
            _lastRetrievedSources = relevantResults;

            if (relevantResults.Count == 0)
            {
                // If no results above threshold, check if we have any results at all
                if (results.Count > 0)
                {
                    _logger.LogDebug(
                        "Results found but below threshold. Best match score: {BestScore}",
                        results.Max(r => r.RelevanceScore));
                }
                return "No relevant documents found for this query. Please try rephrasing your question or note that the information may not be in the knowledge base.";
            }

            // Format results for the LLM
            return FormatSearchResults(relevantResults);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during RAG search for query: {Query}", query);
            return "An error occurred while searching documents. Please try again.";
        }
    }

    /// <summary>
    /// Get document count in the knowledge base.
    /// </summary>
    [KernelFunction("get_document_count")]
    [Description("Get the count of documents available in the knowledge base.")]
    public async Task<string> GetDocumentCountAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // Use a dummy query to check if documents exist
            var dummyEmbedding = new float[1536];
            var results = await _vectorRepository.SearchSimilarAsync(dummyEmbedding, 1000, cancellationToken);
            return $"The knowledge base contains information from {results.Count} document chunks.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting document count");
            return "Unable to retrieve document count at this time.";
        }
    }

    private static string FormatSearchResults(List<SourceDocument> results)
    {
        if (results.Count == 0)
        {
            return "No relevant documents found.";
        }

        var sb = new StringBuilder();
        sb.AppendLine("Here is the relevant information from internal documents:");
        sb.AppendLine();

        for (int i = 0; i < results.Count; i++)
        {
            var result = results[i];
            sb.AppendLine($"--- Source {i + 1}: {result.Title} (Relevance: {result.RelevanceScore:P0}) ---");
            sb.AppendLine(result.Snippet);
            sb.AppendLine();
        }

        sb.AppendLine("---");
        sb.AppendLine("Please use this information to answer the user's question. Cite the source documents when referencing specific information.");

        return sb.ToString();
    }
}
