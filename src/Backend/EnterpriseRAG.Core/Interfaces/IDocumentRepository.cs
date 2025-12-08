using EnterpriseRAG.Core.Models;

namespace EnterpriseRAG.Core.Interfaces;

/// <summary>
/// Repository for document operations.
/// </summary>
public interface IDocumentRepository
{
    /// <summary>
    /// Get a document by its ID.
    /// </summary>
    Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all documents.
    /// </summary>
    Task<List<Document>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Add a new document.
    /// </summary>
    Task<Document> AddAsync(Document document, CancellationToken cancellationToken = default);

    /// <summary>
    /// Update an existing document.
    /// </summary>
    Task UpdateAsync(Document document, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete a document and all related data (chunks, embeddings).
    /// </summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Add chunks to a document.
    /// </summary>
    Task AddChunksAsync(Guid documentId, IEnumerable<DocumentChunk> chunks, CancellationToken cancellationToken = default);
}
