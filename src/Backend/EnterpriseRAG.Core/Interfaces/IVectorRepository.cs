using EnterpriseRAG.Core.Models;

namespace EnterpriseRAG.Core.Interfaces;

/// <summary>
/// Repository for vector storage and similarity search.
/// </summary>
public interface IVectorRepository
{
    /// <summary>
    /// Search for similar documents using vector similarity.
    /// </summary>
    /// <param name="queryEmbedding">The query vector embedding.</param>
    /// <param name="topK">Number of results to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of relevant source documents.</returns>
    Task<List<SourceDocument>> SearchSimilarAsync(
        float[] queryEmbedding,
        int topK = 5,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Store a document with its vector embedding.
    /// </summary>
    /// <param name="id">Document identifier.</param>
    /// <param name="title">Document title.</param>
    /// <param name="content">Document content.</param>
    /// <param name="embedding">Vector embedding.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task StoreDocumentAsync(
        string id,
        string title,
        string content,
        float[] embedding,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Store an embedding for an existing document chunk.
    /// </summary>
    /// <param name="documentChunkId">The ID of the document chunk.</param>
    /// <param name="embedding">The embedding vector.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task StoreEmbeddingAsync(
        Guid documentChunkId,
        float[] embedding,
        CancellationToken cancellationToken = default);
}
