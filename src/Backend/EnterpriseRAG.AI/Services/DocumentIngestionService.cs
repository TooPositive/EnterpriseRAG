using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;

namespace EnterpriseRAG.AI.Services;

/// <summary>
/// Service for ingesting documents into the RAG pipeline.
/// Handles chunking, embedding generation, and storage.
/// </summary>
public class DocumentIngestionService : IDocumentIngestionService
{
    private readonly IDocumentRepository _documentRepository;
    private readonly ITextChunker _textChunker;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorRepository _vectorRepository;
    private readonly ILogger<DocumentIngestionService> _logger;

    public DocumentIngestionService(
        IDocumentRepository documentRepository,
        ITextChunker textChunker,
        IEmbeddingService embeddingService,
        IVectorRepository vectorRepository,
        ILogger<DocumentIngestionService> logger)
    {
        _documentRepository = documentRepository ?? throw new ArgumentNullException(nameof(documentRepository));
        _textChunker = textChunker ?? throw new ArgumentNullException(nameof(textChunker));
        _embeddingService = embeddingService ?? throw new ArgumentNullException(nameof(embeddingService));
        _vectorRepository = vectorRepository ?? throw new ArgumentNullException(nameof(vectorRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<Document> IngestDocumentAsync(
        string title,
        string content,
        string? fileName = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title cannot be null or whitespace.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Content cannot be null or whitespace.", nameof(content));
        }

        _logger.LogInformation(
            "Starting document ingestion. Title: {Title}, FileName: {FileName}, ContentLength: {ContentLength}",
            title, fileName ?? "N/A", content.Length);

        // Create document entity
        var document = new Document
        {
            Title = title,
            Content = content,
            FileName = fileName,
            MimeType = fileName != null ? GetMimeType(fileName) : "text/plain",
            Status = DocumentStatus.Processing
        };

        try
        {
            // Save document first
            document = await _documentRepository.AddAsync(document, cancellationToken);
            _logger.LogDebug("Document saved with ID: {DocumentId}", document.Id);

            // Chunk the content
            var chunks = _textChunker.ChunkText(content);
            _logger.LogDebug("Document chunked into {ChunkCount} chunks", chunks.Count);

            if (chunks.Count == 0)
            {
                _logger.LogWarning("Document {DocumentId} produced no chunks", document.Id);
                document.Status = DocumentStatus.Error;
                await _documentRepository.UpdateAsync(document, cancellationToken);
                return document;
            }

            // Create document chunks
            var documentChunks = chunks.Select(chunk => new DocumentChunk
            {
                DocumentId = document.Id,
                ChunkIndex = chunk.Index,
                Content = chunk.Content,
                TokenCount = chunk.TokenCount
            }).ToList();

            // Save chunks
            await _documentRepository.AddChunksAsync(document.Id, documentChunks, cancellationToken);
            _logger.LogDebug("Saved {ChunkCount} chunks for document {DocumentId}", documentChunks.Count, document.Id);

            // Generate embeddings for all chunks
            var chunkContents = documentChunks.Select(c => c.Content).ToList();
            var embeddings = await _embeddingService.GenerateEmbeddingsAsync(chunkContents, cancellationToken);
            _logger.LogDebug("Generated {EmbeddingCount} embeddings", embeddings.Count);

            // Store embeddings
            for (int i = 0; i < documentChunks.Count; i++)
            {
                await _vectorRepository.StoreEmbeddingAsync(
                    documentChunks[i].Id,
                    embeddings[i],
                    cancellationToken);
            }

            // Update document status to Ready
            document.Status = DocumentStatus.Ready;
            document.UpdatedAt = DateTimeOffset.UtcNow;
            await _documentRepository.UpdateAsync(document, cancellationToken);

            _logger.LogInformation(
                "Document ingestion completed. ID: {DocumentId}, Chunks: {ChunkCount}",
                document.Id, chunks.Count);

            return document;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during document ingestion for {DocumentId}", document.Id);

            // Update status to Error
            document.Status = DocumentStatus.Error;
            document.UpdatedAt = DateTimeOffset.UtcNow;

            try
            {
                await _documentRepository.UpdateAsync(document, cancellationToken);
            }
            catch (Exception updateEx)
            {
                _logger.LogError(updateEx, "Failed to update document status to Error for {DocumentId}", document.Id);
            }

            throw;
        }
    }

    /// <inheritdoc />
    public Task<Document> IngestTextAsync(
        string title,
        string content,
        CancellationToken cancellationToken = default)
    {
        return IngestDocumentAsync(title, content, null, cancellationToken);
    }

    private static string GetMimeType(string fileName)
    {
        var extension = Path.GetExtension(fileName)?.ToLowerInvariant();
        return extension switch
        {
            ".pdf" => "application/pdf",
            ".txt" => "text/plain",
            ".md" => "text/markdown",
            ".html" => "text/html",
            ".htm" => "text/html",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".json" => "application/json",
            ".xml" => "application/xml",
            _ => "application/octet-stream"
        };
    }
}
