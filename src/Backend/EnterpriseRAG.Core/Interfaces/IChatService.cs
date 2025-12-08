using EnterpriseRAG.Core.Models;

namespace EnterpriseRAG.Core.Interfaces;

/// <summary>
/// Core chat service interface for processing messages.
/// </summary>
public interface IChatService
{
    /// <summary>
    /// Process a chat message and return a response.
    /// </summary>
    /// <param name="request">The chat request containing the message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Chat response with message, UI payload, and metrics.</returns>
    Task<ChatResponse> ChatAsync(ChatRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stream a chat response token by token using SSE.
    /// </summary>
    /// <param name="request">The chat request containing the message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Async enumerable of stream tokens, ending with a final complete response.</returns>
    IAsyncEnumerable<StreamToken> StreamChatAsync(ChatRequest request, CancellationToken cancellationToken = default);
}
