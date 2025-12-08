using System.Text.Json;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseRAG.Api.Endpoints;

/// <summary>
/// Chat API endpoints for AI-powered conversations.
/// </summary>
public static class ChatEndpoints
{
    /// <summary>
    /// Map chat endpoints to the application.
    /// </summary>
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/chat")
            .WithTags("Chat")
            .WithOpenApi();

        group.MapPost("/", HandleChatAsync)
            .WithName("SendMessage")
            .WithDescription("Send a message to the AI assistant and receive a response")
            .Produces<ChatResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("/stream", HandleStreamChatAsync)
            .WithName("StreamMessage")
            .WithDescription("Stream a chat response token by token using Server-Sent Events (SSE)")
            .Produces(StatusCodes.Status200OK, contentType: "text/event-stream")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("/health", HandleHealthCheckAsync)
            .WithName("ChatHealthCheck")
            .WithDescription("Check the health of the chat service")
            .Produces<ChatHealthResponse>(StatusCodes.Status200OK);

        return routes;
    }

    /// <summary>
    /// Handle incoming chat requests.
    /// </summary>
    private static async Task<IResult> HandleChatAsync(
        [FromBody] ChatRequest request,
        IChatService chatService,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        // Validate request
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                { "Message", new[] { "Message cannot be empty" } }
            });
        }

        logger.LogInformation(
            "Received chat request. ConversationId: {ConversationId}, Message length: {Length}",
            request.ConversationId ?? "new",
            request.Message.Length);

        try
        {
            var response = await chatService.ChatAsync(request, cancellationToken);
            return Results.Ok(response);
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Chat request cancelled");
            return Results.StatusCode(499); // Client Closed Request
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing chat request");
            return Results.Problem(
                title: "Chat Processing Error",
                detail: "An error occurred while processing your message. Please try again.",
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// Handle streaming chat requests using Server-Sent Events.
    /// </summary>
    private static async Task HandleStreamChatAsync(
        [FromQuery] string message,
        [FromQuery] string? conversationId,
        IChatService chatService,
        HttpContext context,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        // Validate request
        if (string.IsNullOrWhiteSpace(message))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new Dictionary<string, string[]>
            {
                { "Message", new[] { "Message query parameter is required" } }
            }, cancellationToken);
            return;
        }

        logger.LogInformation(
            "Received streaming chat request. ConversationId: {ConversationId}, Message length: {Length}",
            conversationId ?? "new",
            message.Length);

        // Set SSE headers
        context.Response.ContentType = "text/event-stream";
        context.Response.Headers.CacheControl = "no-cache";
        context.Response.Headers.Connection = "keep-alive";

        var request = new ChatRequest(message, conversationId);

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        try
        {
            await foreach (var token in chatService.StreamChatAsync(request, cancellationToken))
            {
                var data = JsonSerializer.Serialize(token, jsonOptions);
                await context.Response.WriteAsync($"data: {data}\n\n", cancellationToken);
                await context.Response.Body.FlushAsync(cancellationToken);
            }

            // Send completion signal that frontend expects
            await context.Response.WriteAsync("data: [DONE]\n\n", cancellationToken);
            await context.Response.Body.FlushAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Streaming chat request cancelled");
            // Client disconnected, no need to respond
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during streaming chat");
            // If we haven't started streaming yet, we can send an error
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsJsonAsync(new
                {
                    title = "Streaming Error",
                    detail = "An error occurred while streaming the response."
                }, cancellationToken);
            }
            else
            {
                // Stream an error event
                var errorData = JsonSerializer.Serialize(new
                {
                    error = true,
                    message = "An error occurred while streaming the response."
                }, jsonOptions);
                await context.Response.WriteAsync($"data: {errorData}\n\n", cancellationToken);
                await context.Response.Body.FlushAsync(cancellationToken);
            }
        }
    }

    /// <summary>
    /// Health check for the chat service.
    /// </summary>
    private static Task<IResult> HandleHealthCheckAsync(
        IServiceProvider services)
    {
        var chatService = services.GetService<IChatService>();
        var isHealthy = chatService is not null;

        var response = new ChatHealthResponse(
            Status: isHealthy ? "Healthy" : "Unhealthy",
            ServiceConfigured: isHealthy,
            Timestamp: DateTime.UtcNow
        );

        return Task.FromResult(Results.Ok(response));
    }
}

/// <summary>
/// Response model for chat service health check.
/// </summary>
public record ChatHealthResponse(
    string Status,
    bool ServiceConfigured,
    DateTime Timestamp
);
