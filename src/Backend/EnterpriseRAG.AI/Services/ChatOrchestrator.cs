using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using EnterpriseRAG.AI.Plugins;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace EnterpriseRAG.AI.Services;

/// <summary>
/// Orchestrates chat interactions using Semantic Kernel with RAG capabilities.
/// </summary>
public class ChatOrchestrator : IChatService
{
    private readonly Kernel _kernel;
    private readonly IChatCompletionService? _chatCompletion;
    private readonly RAGPlugin _ragPlugin;
    private readonly EmailPlugin _emailPlugin;
    private readonly CalendarPlugin _calendarPlugin;
    private readonly SearchPlugin _searchPlugin;
    private readonly UIPlugin _uiPlugin;
    private readonly ISemanticCache? _semanticCache;
    private readonly IEmbeddingService _embeddingService;
    private readonly CacheSettings _cacheSettings;
    private readonly AzureAISettings _settings;
    private readonly ILogger<ChatOrchestrator> _logger;
    private readonly bool _isMockMode;

    // Cost estimates per 1K tokens (GPT-4o pricing)
    private const decimal InputCostPer1KTokens = 0.005m;
    private const decimal OutputCostPer1KTokens = 0.015m;

    /// <summary>
    /// System prompt for the AI assistant with full plugin capabilities.
    /// </summary>
    private const string SystemPrompt = """
        You are an intelligent enterprise assistant powered by RAG (Retrieval Augmented Generation).
        You help users with questions about company policies, documents, business data, and can perform actions on their behalf.

        ## Available Capabilities

        ### 1. Document Search (RAG)
        - Use search_documents to find information from internal company documents, policies, contracts, and knowledge base
        - ALWAYS search documents first when answering questions about company information

        ### 2. Email
        - Use send_email to send emails on behalf of the user
        - Use draft_email to create email drafts for review before sending

        ### 3. Calendar
        - Use schedule_meeting to book meetings and appointments
        - Use get_upcoming_meetings to check the user's schedule
        - Use cancel_meeting to cancel existing meetings

        ### 4. Web Search
        - Use search_web for current events, external information, or topics not in internal documents
        - Use search_docs for technical documentation and learning resources

        ### 5. Data Visualization (Generative UI)
        - Use show_chart to display data as charts (bar, line, pie, doughnut, radar, polarArea)
        - Use show_table to present structured data in table format
        - Use show_cards to display KPIs, metrics, or summary information as cards
        - Use show_text to present formatted text with markdown support
        - ALWAYS use these UI functions when presenting numerical data, comparisons, or lists

        ## Guidelines
        - ALWAYS use search_documents when the question might relate to internal company information
        - When presenting data, ALWAYS use appropriate visualization (show_chart for trends/comparisons, show_table for lists, show_cards for KPIs)
        - For scheduling requests, confirm details before creating meetings
        - For email requests, consider drafting first unless the user explicitly asks to send immediately
        - Be helpful, accurate, and concise
        - If you don't know something and cannot find it in documents or web search, say so clearly
        - When referencing documents, cite your sources specifically (mention document title)
        - Never make up information - only use facts from retrieved documents or search results
        - For complex requests, break down your response into clear steps
        """;

    public ChatOrchestrator(
        Kernel kernel,
        RAGPlugin ragPlugin,
        EmailPlugin emailPlugin,
        CalendarPlugin calendarPlugin,
        SearchPlugin searchPlugin,
        UIPlugin uiPlugin,
        IEmbeddingService embeddingService,
        IOptions<AzureAISettings> settings,
        IOptions<CacheSettings> cacheSettings,
        ILogger<ChatOrchestrator> logger,
        ISemanticCache? semanticCache = null)
    {
        _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
        _ragPlugin = ragPlugin ?? throw new ArgumentNullException(nameof(ragPlugin));
        _emailPlugin = emailPlugin ?? throw new ArgumentNullException(nameof(emailPlugin));
        _calendarPlugin = calendarPlugin ?? throw new ArgumentNullException(nameof(calendarPlugin));
        _searchPlugin = searchPlugin ?? throw new ArgumentNullException(nameof(searchPlugin));
        _uiPlugin = uiPlugin ?? throw new ArgumentNullException(nameof(uiPlugin));
        _embeddingService = embeddingService ?? throw new ArgumentNullException(nameof(embeddingService));
        _settings = settings.Value;
        _cacheSettings = cacheSettings?.Value ?? new CacheSettings();
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _semanticCache = semanticCache;
        _isMockMode = !_settings.IsConfigured;

        if (_isMockMode)
        {
            _logger.LogWarning("ChatOrchestrator running in MOCK mode - Azure AI not configured");
            _chatCompletion = null;
        }
        else
        {
            _chatCompletion = kernel.GetRequiredService<IChatCompletionService>();

            // Register all plugins with the kernel
            _kernel.ImportPluginFromObject(_ragPlugin, "RAG");
            _kernel.ImportPluginFromObject(_emailPlugin, "Email");
            _kernel.ImportPluginFromObject(_calendarPlugin, "Calendar");
            _kernel.ImportPluginFromObject(_searchPlugin, "Search");
            _kernel.ImportPluginFromObject(_uiPlugin, "UI");
            _logger.LogInformation("All plugins registered with Semantic Kernel: RAG, Email, Calendar, Search, UI");
        }

        _logger.LogInformation(
            "ChatOrchestrator initialized. Cache enabled: {CacheEnabled}, Mock mode: {IsMockMode}",
            _cacheSettings.Enabled && _semanticCache != null,
            _isMockMode);
    }

    /// <summary>
    /// Process a chat message and return a response.
    /// </summary>
    public async Task<ChatResponse> ChatAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var conversationId = request.ConversationId ?? Guid.NewGuid().ToString();

        _logger.LogInformation(
            "Processing chat request for conversation {ConversationId}, Mock mode: {IsMockMode}",
            conversationId,
            _isMockMode);

        // Clear previous state before processing
        _ragPlugin.ClearLastRetrievedSources();
        _uiPlugin.ClearLastGeneratedUI();

        // Try semantic cache first (if enabled and available)
        var queryEmbedding = await TryGetQueryEmbeddingAsync(request.Message, cancellationToken);
        var cachedResponse = await TryGetCachedResponseAsync(request.Message, queryEmbedding, cancellationToken);

        if (cachedResponse != null)
        {
            stopwatch.Stop();
            _logger.LogInformation(
                "Cache HIT for conversation {ConversationId}. Original query: {OriginalQuery}, Latency: {LatencyMs}ms",
                conversationId,
                cachedResponse.OriginalQuery,
                stopwatch.ElapsedMilliseconds);

            // Record cache hit with estimated cost savings
            var estimatedCostSaved = cachedResponse.Response.Metrics.EstimatedCost;
            await RecordCacheQueryAsync(true, estimatedCostSaved, cancellationToken);

            // Return cached response with updated metrics
            return cachedResponse.Response with
            {
                ConversationId = conversationId,
                Metrics = cachedResponse.Response.Metrics with
                {
                    CacheHit = true,
                    LatencyMs = stopwatch.ElapsedMilliseconds
                }
            };
        }

        // Record cache miss
        await RecordCacheQueryAsync(false, 0, cancellationToken);

        if (_isMockMode)
        {
            var mockResponse = await CreateMockResponseWithRAGAsync(request, conversationId, stopwatch, cancellationToken);
            await TryCacheResponseAsync(request.Message, queryEmbedding, mockResponse, cancellationToken);
            return mockResponse;
        }

        try
        {
            var chatHistory = new ChatHistory(SystemPrompt);
            chatHistory.AddUserMessage(request.Message);

            // Configure execution settings with auto function calling
            // Note: MaxTokens and Temperature removed for compatibility with newer models (o1, gpt-5.x)
            // that have different parameter requirements
            var executionSettings = new OpenAIPromptExecutionSettings
            {
                ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions
            };

            var result = await _chatCompletion!.GetChatMessageContentAsync(
                chatHistory,
                executionSettings,
                _kernel,
                cancellationToken);

            stopwatch.Stop();

            // Get retrieved sources from RAG plugin
            var sources = _ragPlugin.LastRetrievedSources.ToList();

            // Get any UI payload generated by the UI plugin
            var uiPayload = _uiPlugin.LastGeneratedUI;

            // Extract token usage from metadata if available
            var (inputTokens, outputTokens) = ExtractTokenUsage(result);
            var totalTokens = inputTokens + outputTokens;
            var estimatedCost = CalculateCost(inputTokens, outputTokens);

            _logger.LogInformation(
                "Chat completed for {ConversationId}. Tokens: {TokensUsed}, Cost: ${Cost:F6}, Sources: {SourceCount}, UI: {HasUI}, Latency: {LatencyMs}ms",
                conversationId,
                totalTokens,
                estimatedCost,
                sources.Count,
                uiPayload != null,
                stopwatch.ElapsedMilliseconds);

            var response = new ChatResponse(
                ConversationId: conversationId,
                Message: result.Content ?? string.Empty,
                UI: uiPayload,
                Sources: sources,
                Metrics: new ChatMetrics(
                    TokensUsed: totalTokens,
                    EstimatedCost: estimatedCost,
                    CacheHit: false,
                    RetrievedDocuments: sources.Count,
                    LatencyMs: stopwatch.ElapsedMilliseconds
                )
            );

            // Cache the response for future similar queries
            await TryCacheResponseAsync(request.Message, queryEmbedding, response, cancellationToken);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat request for conversation {ConversationId}", conversationId);
            throw;
        }
    }

    private async Task<float[]?> TryGetQueryEmbeddingAsync(string query, CancellationToken cancellationToken)
    {
        if (_semanticCache == null || !_cacheSettings.Enabled)
        {
            return null;
        }

        try
        {
            return await _embeddingService.GenerateEmbeddingAsync(query, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to generate query embedding for caching");
            return null;
        }
    }

    private async Task<CachedResponse?> TryGetCachedResponseAsync(
        string query,
        float[]? queryEmbedding,
        CancellationToken cancellationToken)
    {
        if (_semanticCache == null || !_cacheSettings.Enabled || queryEmbedding == null)
        {
            return null;
        }

        try
        {
            return await _semanticCache.GetSimilarAsync(
                query,
                queryEmbedding,
                _cacheSettings.SimilarityThreshold,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to check semantic cache");
            return null;
        }
    }

    private async Task TryCacheResponseAsync(
        string query,
        float[]? queryEmbedding,
        ChatResponse response,
        CancellationToken cancellationToken)
    {
        if (_semanticCache == null || !_cacheSettings.Enabled || queryEmbedding == null)
        {
            return;
        }

        try
        {
            await _semanticCache.SetAsync(query, queryEmbedding, response, cancellationToken);
            _logger.LogDebug("Cached response for query: {Query}", query);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cache response");
        }
    }

    private async Task RecordCacheQueryAsync(bool isHit, decimal costSaved, CancellationToken cancellationToken)
    {
        if (_semanticCache == null)
        {
            return;
        }

        try
        {
            await _semanticCache.RecordQueryAsync(isHit, costSaved, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to record cache query metrics");
        }
    }

    private async Task<ChatResponse> CreateMockResponseWithRAGAsync(
        ChatRequest request,
        string conversationId,
        Stopwatch stopwatch,
        CancellationToken cancellationToken)
    {
        // In mock mode, still try to perform RAG search to test the pipeline
        var sources = new List<SourceDocument>();
        var ragContext = string.Empty;

        try
        {
            ragContext = await _ragPlugin.SearchDocumentsAsync(request.Message, cancellationToken);
            sources = _ragPlugin.LastRetrievedSources.ToList();
            _logger.LogDebug("Mock mode RAG search returned {SourceCount} sources", sources.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "RAG search failed in mock mode");
        }

        stopwatch.Stop();

        var mockMessage = $"""
            [MOCK MODE - Azure AI not configured]

            Received your message: "{request.Message}"

            RAG Search Results: {(sources.Count > 0 ? $"Found {sources.Count} relevant documents" : "No relevant documents found")}

            {(sources.Count > 0 ? $"Context retrieved:\n{ragContext}" : "")}

            This is a mock response. To enable real AI responses:
            1. Configure AzureAI:Endpoint in appsettings.json or environment variable
            2. Configure AzureAI:ApiKey in appsettings.json or environment variable
            3. Ensure your Azure AI Foundry deployment is active

            Example configuration:
            - AzureAI__Endpoint=https://your-resource.openai.azure.com/
            - AzureAI__ApiKey=your-api-key
            """;

        return new ChatResponse(
            ConversationId: conversationId,
            Message: mockMessage,
            UI: null,
            Sources: sources,
            Metrics: new ChatMetrics(
                TokensUsed: 0,
                EstimatedCost: 0m,
                CacheHit: false,
                RetrievedDocuments: sources.Count,
                LatencyMs: stopwatch.ElapsedMilliseconds
            )
        );
    }

    /// <summary>
    /// Stream a chat response token by token using SSE.
    /// </summary>
    public async IAsyncEnumerable<StreamToken> StreamChatAsync(
        ChatRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var conversationId = request.ConversationId ?? Guid.NewGuid().ToString();

        _logger.LogInformation(
            "Starting streaming chat for conversation {ConversationId}, Mock mode: {IsMockMode}",
            conversationId,
            _isMockMode);

        // Clear previous state before processing
        _ragPlugin.ClearLastRetrievedSources();
        _uiPlugin.ClearLastGeneratedUI();

        if (_isMockMode)
        {
            // Mock streaming: simulate token-by-token streaming
            await foreach (var token in StreamMockResponseAsync(request, conversationId, stopwatch, cancellationToken))
            {
                yield return token;
            }
            yield break;
        }

        // Real streaming with Semantic Kernel
        var chatHistory = new ChatHistory(SystemPrompt);
        chatHistory.AddUserMessage(request.Message);

        var executionSettings = new OpenAIPromptExecutionSettings
        {
            ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions
        };

        var responseBuilder = new StringBuilder();
        var tokenCount = 0;

        try
        {
            await foreach (var chunk in _chatCompletion!.GetStreamingChatMessageContentsAsync(
                chatHistory,
                executionSettings,
                _kernel,
                cancellationToken))
            {
                if (!string.IsNullOrEmpty(chunk.Content))
                {
                    responseBuilder.Append(chunk.Content);
                    tokenCount++;

                    yield return new StreamToken(
                        Token: chunk.Content,
                        IsComplete: false,
                        FinalResponse: null
                    );
                }
            }

            stopwatch.Stop();

            // Get sources and UI payload
            var sources = _ragPlugin.LastRetrievedSources.ToList();
            var uiPayload = _uiPlugin.LastGeneratedUI;

            // Estimate tokens (streaming doesn't always provide exact counts)
            var estimatedOutputTokens = Math.Max(1, responseBuilder.Length / 4);
            var estimatedCost = CalculateCost(0, estimatedOutputTokens);

            _logger.LogInformation(
                "Streaming completed for {ConversationId}. Tokens: ~{TokensUsed}, Sources: {SourceCount}, UI: {HasUI}, Latency: {LatencyMs}ms",
                conversationId,
                estimatedOutputTokens,
                sources.Count,
                uiPayload != null,
                stopwatch.ElapsedMilliseconds);

            // Yield final response with complete metadata
            var finalResponse = new ChatResponse(
                ConversationId: conversationId,
                Message: responseBuilder.ToString(),
                UI: uiPayload,
                Sources: sources,
                Metrics: new ChatMetrics(
                    TokensUsed: estimatedOutputTokens,
                    EstimatedCost: estimatedCost,
                    CacheHit: false,
                    RetrievedDocuments: sources.Count,
                    LatencyMs: stopwatch.ElapsedMilliseconds
                )
            );

            yield return new StreamToken(
                Token: string.Empty,
                IsComplete: true,
                FinalResponse: finalResponse
            );
        }
        finally
        {
            stopwatch.Stop();
        }
    }

    private async IAsyncEnumerable<StreamToken> StreamMockResponseAsync(
        ChatRequest request,
        string conversationId,
        Stopwatch stopwatch,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // Perform RAG search in mock mode
        var sources = new List<SourceDocument>();
        var ragContext = string.Empty;

        try
        {
            ragContext = await _ragPlugin.SearchDocumentsAsync(request.Message, cancellationToken);
            sources = _ragPlugin.LastRetrievedSources.ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "RAG search failed in mock streaming mode");
        }

        var mockMessage = $"""
            [MOCK MODE - Azure AI not configured]

            Received your message: "{request.Message}"

            RAG Search Results: {(sources.Count > 0 ? $"Found {sources.Count} relevant documents" : "No relevant documents found")}

            {(sources.Count > 0 ? $"Context retrieved:\n{ragContext}" : "")}

            This is a mock streaming response. To enable real AI responses:
            1. Configure AzureAI:Endpoint in appsettings.json or environment variable
            2. Configure AzureAI:ApiKey in appsettings.json or environment variable
            """;

        // Simulate token-by-token streaming with word-level chunks
        var words = mockMessage.Split(' ');
        foreach (var word in words)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                yield break;
            }

            // Simulate network delay for realistic streaming
            await Task.Delay(30, cancellationToken);

            yield return new StreamToken(
                Token: word + " ",
                IsComplete: false,
                FinalResponse: null
            );
        }

        stopwatch.Stop();

        // Yield final response
        var finalResponse = new ChatResponse(
            ConversationId: conversationId,
            Message: mockMessage,
            UI: null,
            Sources: sources,
            Metrics: new ChatMetrics(
                TokensUsed: 0,
                EstimatedCost: 0m,
                CacheHit: false,
                RetrievedDocuments: sources.Count,
                LatencyMs: stopwatch.ElapsedMilliseconds
            )
        );

        yield return new StreamToken(
            Token: string.Empty,
            IsComplete: true,
            FinalResponse: finalResponse
        );
    }

    private static (int inputTokens, int outputTokens) ExtractTokenUsage(ChatMessageContent result)
    {
        // Try to extract token usage from metadata
        if (result.Metadata?.TryGetValue("Usage", out var usageObj) == true && usageObj is not null)
        {
            // Azure OpenAI provides usage info in metadata
            var usageType = usageObj.GetType();
            var promptTokensProp = usageType.GetProperty("InputTokenCount") ?? usageType.GetProperty("PromptTokens");
            var completionTokensProp = usageType.GetProperty("OutputTokenCount") ?? usageType.GetProperty("CompletionTokens");

            var inputTokens = promptTokensProp?.GetValue(usageObj) as int? ?? 0;
            var outputTokens = completionTokensProp?.GetValue(usageObj) as int? ?? 0;

            return (inputTokens, outputTokens);
        }

        // Fallback: estimate based on content length (rough approximation: 4 chars = 1 token)
        var contentLength = result.Content?.Length ?? 0;
        var estimatedOutputTokens = Math.Max(1, contentLength / 4);
        return (0, estimatedOutputTokens);
    }

    private static decimal CalculateCost(int inputTokens, int outputTokens)
    {
        var inputCost = (inputTokens / 1000m) * InputCostPer1KTokens;
        var outputCost = (outputTokens / 1000m) * OutputCostPer1KTokens;
        return inputCost + outputCost;
    }
}
