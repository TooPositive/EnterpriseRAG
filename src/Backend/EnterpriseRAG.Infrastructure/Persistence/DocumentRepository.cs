using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EnterpriseRAG.Infrastructure.Persistence;

/// <summary>
/// Repository for document operations using Entity Framework Core.
/// </summary>
public class DocumentRepository : IDocumentRepository
{
    private readonly AppDbContext _context;
    private readonly ILogger<DocumentRepository> _logger;

    public DocumentRepository(AppDbContext context, ILogger<DocumentRepository> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .Include(d => d.Chunks)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<Document>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .Include(d => d.Chunks)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Document> AddAsync(Document document, CancellationToken cancellationToken = default)
    {
        if (document == null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        try
        {
            _context.Documents.Add(document);
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogDebug("Added document {DocumentId}: {Title}", document.Id, document.Title);
            return document;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding document: {Title}", document.Title);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(Document document, CancellationToken cancellationToken = default)
    {
        if (document == null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        document.UpdatedAt = DateTimeOffset.UtcNow;
        _context.Documents.Update(document);
        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var document = await _context.Documents
            .Include(d => d.Chunks)
                .ThenInclude(c => c.Embedding)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (document != null)
        {
            // Cascade delete will handle chunks and embeddings due to FK configuration
            _context.Documents.Remove(document);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task AddChunksAsync(
        Guid documentId,
        IEnumerable<DocumentChunk> chunks,
        CancellationToken cancellationToken = default)
    {
        if (chunks == null)
        {
            throw new ArgumentNullException(nameof(chunks));
        }

        var chunkList = chunks.ToList();
        if (chunkList.Count == 0)
        {
            return;
        }

        // Verify document exists
        var documentExists = await _context.Documents
            .AnyAsync(d => d.Id == documentId, cancellationToken);

        if (!documentExists)
        {
            throw new InvalidOperationException($"Document with ID {documentId} not found.");
        }

        // Ensure all chunks have correct document ID
        foreach (var chunk in chunkList)
        {
            chunk.DocumentId = documentId;
        }

        _context.DocumentChunks.AddRange(chunkList);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
