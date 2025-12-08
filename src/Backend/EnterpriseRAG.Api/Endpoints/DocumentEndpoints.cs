using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseRAG.Api.Endpoints;

/// <summary>
/// Document API endpoints for document ingestion and management.
/// </summary>
public static class DocumentEndpoints
{
    /// <summary>
    /// Map document endpoints to the application.
    /// </summary>
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/documents")
            .WithTags("Documents")
            .WithOpenApi();

        group.MapPost("/ingest", HandleIngestAsync)
            .WithName("IngestDocument")
            .WithDescription("Ingest a document into the RAG knowledge base")
            .Produces<DocumentResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("/", HandleGetAllAsync)
            .WithName("GetAllDocuments")
            .WithDescription("Get all documents in the knowledge base")
            .Produces<List<DocumentSummary>>(StatusCodes.Status200OK);

        group.MapGet("/{id:guid}", HandleGetByIdAsync)
            .WithName("GetDocumentById")
            .WithDescription("Get a document by its ID")
            .Produces<DocumentResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}", HandleDeleteAsync)
            .WithName("DeleteDocument")
            .WithDescription("Delete a document and all its embeddings")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/search", HandleSearchAsync)
            .WithName("SearchDocuments")
            .WithDescription("Search documents using semantic similarity")
            .Produces<SearchResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        return routes;
    }

    /// <summary>
    /// Handle document ingestion requests.
    /// </summary>
    private static async Task<IResult> HandleIngestAsync(
        [FromBody] IngestDocumentRequest request,
        IDocumentIngestionService ingestionService,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        // Validate request
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                { "Title", new[] { "Title cannot be empty" } }
            });
        }

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                { "Content", new[] { "Content cannot be empty" } }
            });
        }

        logger.LogInformation(
            "Ingesting document. Title: {Title}, ContentLength: {Length}",
            request.Title,
            request.Content.Length);

        try
        {
            var document = await ingestionService.IngestDocumentAsync(
                request.Title,
                request.Content,
                request.FileName,
                cancellationToken);

            return Results.Ok(new DocumentResponse(
                Id: document.Id,
                Title: document.Title,
                FileName: document.FileName,
                Status: document.Status.ToString(),
                ChunkCount: document.Chunks.Count,
                CreatedAt: document.CreatedAt,
                UpdatedAt: document.UpdatedAt
            ));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error ingesting document: {Title}", request.Title);
            return Results.Problem(
                title: "Document Ingestion Error",
                detail: "An error occurred while ingesting the document. Please try again.",
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// Handle get all documents request.
    /// </summary>
    private static async Task<IResult> HandleGetAllAsync(
        IDocumentRepository repository,
        CancellationToken cancellationToken)
    {
        var documents = await repository.GetAllAsync(cancellationToken);

        var summaries = documents.Select(d => new DocumentSummary(
            Id: d.Id,
            Title: d.Title,
            FileName: d.FileName,
            Status: d.Status.ToString(),
            ChunkCount: d.Chunks.Count,
            CreatedAt: d.CreatedAt
        )).ToList();

        return Results.Ok(summaries);
    }

    /// <summary>
    /// Handle get document by ID request.
    /// </summary>
    private static async Task<IResult> HandleGetByIdAsync(
        Guid id,
        IDocumentRepository repository,
        CancellationToken cancellationToken)
    {
        var document = await repository.GetByIdAsync(id, cancellationToken);

        if (document == null)
        {
            return Results.NotFound();
        }

        return Results.Ok(new DocumentResponse(
            Id: document.Id,
            Title: document.Title,
            FileName: document.FileName,
            Status: document.Status.ToString(),
            ChunkCount: document.Chunks.Count,
            CreatedAt: document.CreatedAt,
            UpdatedAt: document.UpdatedAt
        ));
    }

    /// <summary>
    /// Handle delete document request.
    /// </summary>
    private static async Task<IResult> HandleDeleteAsync(
        Guid id,
        IDocumentRepository repository,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        var document = await repository.GetByIdAsync(id, cancellationToken);

        if (document == null)
        {
            return Results.NotFound();
        }

        logger.LogInformation("Deleting document {DocumentId}: {Title}", id, document.Title);

        await repository.DeleteAsync(id, cancellationToken);

        return Results.NoContent();
    }

    /// <summary>
    /// Handle document search request.
    /// </summary>
    private static async Task<IResult> HandleSearchAsync(
        [FromBody] SearchRequest request,
        IEmbeddingService embeddingService,
        IVectorRepository vectorRepository,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        // Validate request
        if (string.IsNullOrWhiteSpace(request.Query))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                { "Query", new[] { "Query cannot be empty" } }
            });
        }

        logger.LogInformation("Searching documents. Query: {Query}, TopK: {TopK}", request.Query, request.TopK);

        try
        {
            // Generate embedding for the query
            var embedding = await embeddingService.GenerateEmbeddingAsync(request.Query, cancellationToken);

            // Search for similar documents
            var results = await vectorRepository.SearchSimilarAsync(
                embedding,
                request.TopK ?? 5,
                cancellationToken);

            return Results.Ok(new SearchResponse(
                Query: request.Query,
                Results: results,
                TotalResults: results.Count
            ));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error searching documents for query: {Query}", request.Query);
            return Results.Problem(
                title: "Search Error",
                detail: "An error occurred while searching documents. Please try again.",
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}

// Request/Response DTOs

/// <summary>
/// Request to ingest a document.
/// </summary>
public record IngestDocumentRequest(
    string Title,
    string Content,
    string? FileName = null
);

/// <summary>
/// Response for document operations.
/// </summary>
public record DocumentResponse(
    Guid Id,
    string Title,
    string? FileName,
    string Status,
    int ChunkCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

/// <summary>
/// Summary of a document for list operations.
/// </summary>
public record DocumentSummary(
    Guid Id,
    string Title,
    string? FileName,
    string Status,
    int ChunkCount,
    DateTimeOffset CreatedAt
);

/// <summary>
/// Request to search documents.
/// </summary>
public record SearchRequest(
    string Query,
    int? TopK = 5
);

/// <summary>
/// Response from document search.
/// </summary>
public record SearchResponse(
    string Query,
    List<SourceDocument> Results,
    int TotalResults
);
