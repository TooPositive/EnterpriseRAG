using System.Text.Json;

namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Request model for chat endpoint.
/// </summary>
public record ChatRequest(
    string Message,
    string? ConversationId = null
);

/// <summary>
/// Response model for chat endpoint with Generative UI support.
/// </summary>
public record ChatResponse(
    string ConversationId,
    string Message,
    GenerativeUIPayload? UI,
    List<SourceDocument> Sources,
    ChatMetrics Metrics
);

/// <summary>
/// Payload for server-driven UI rendering.
/// </summary>
public record GenerativeUIPayload(
    string Type,  // "chart" | "table" | "cards" | "form" | "text"
    JsonElement Data,
    List<UIAction>? Actions
);

/// <summary>
/// Action that can be triggered from Generative UI.
/// </summary>
public record UIAction(
    string Label,
    string ActionType,  // "prompt" | "link" | "function"
    string Value
);

/// <summary>
/// Metrics for observability and cost tracking.
/// </summary>
public record ChatMetrics(
    int TokensUsed,
    decimal EstimatedCost,
    bool CacheHit,
    int RetrievedDocuments,
    double LatencyMs
);

/// <summary>
/// Represents a streaming token in SSE response.
/// </summary>
public record StreamToken(
    string Token,
    bool IsComplete = false,
    ChatResponse? FinalResponse = null
);
