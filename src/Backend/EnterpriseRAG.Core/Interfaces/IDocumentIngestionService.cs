using EnterpriseRAG.Core.Models;

namespace EnterpriseRAG.Core.Interfaces;

/// <summary>
/// Service for ingesting documents into the RAG pipeline.
/// Handles chunking, embedding generation, and storage.
/// </summary>
public interface IDocumentIngestionService
{
    /// <summary>
    /// Ingest a document into the RAG pipeline.
    /// </summary>
    /// <param name="title">Title of the document.</param>
    /// <param name="content">Full text content of the document.</param>
    /// <param name="fileName">Optional original filename.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The ingested document with status.</returns>
    Task<Document> IngestDocumentAsync(
        string title,
        string content,
        string? fileName = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Ingest plain text as a document.
    /// </summary>
    /// <param name="title">Title for the text.</param>
    /// <param name="content">The text content.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The ingested document with status.</returns>
    Task<Document> IngestTextAsync(
        string title,
        string content,
        CancellationToken cancellationToken = default);
}
