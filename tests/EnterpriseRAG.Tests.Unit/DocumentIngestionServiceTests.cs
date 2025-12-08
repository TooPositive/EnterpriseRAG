using EnterpriseRAG.AI.Services;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseRAG.Tests.Unit;

public class DocumentIngestionServiceTests
{
    private readonly Mock<IDocumentRepository> _documentRepositoryMock;
    private readonly Mock<ITextChunker> _textChunkerMock;
    private readonly Mock<IEmbeddingService> _embeddingServiceMock;
    private readonly Mock<IVectorRepository> _vectorRepositoryMock;
    private readonly Mock<ILogger<DocumentIngestionService>> _loggerMock;
    private readonly DocumentIngestionService _service;

    public DocumentIngestionServiceTests()
    {
        _documentRepositoryMock = new Mock<IDocumentRepository>();
        _textChunkerMock = new Mock<ITextChunker>();
        _embeddingServiceMock = new Mock<IEmbeddingService>();
        _vectorRepositoryMock = new Mock<IVectorRepository>();
        _loggerMock = new Mock<ILogger<DocumentIngestionService>>();

        _service = new DocumentIngestionService(
            _documentRepositoryMock.Object,
            _textChunkerMock.Object,
            _embeddingServiceMock.Object,
            _vectorRepositoryMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task IngestDocumentAsync_WithValidInput_CreatesDocument()
    {
        // Arrange
        var title = "Test Document";
        var content = "This is test content.";

        var chunks = new List<TextChunk>
        {
            new TextChunk("This is test content.", 0, 5)
        };

        _textChunkerMock
            .Setup(c => c.ChunkText(content, It.IsAny<int>(), It.IsAny<int>()))
            .Returns(chunks);

        _documentRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Document doc, CancellationToken _) => doc);

        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<float[]> { new float[1536] });

        // Act
        var result = await _service.IngestDocumentAsync(title, content);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(title, result.Title);
        Assert.Equal(content, result.Content);
    }

    [Fact]
    public async Task IngestDocumentAsync_WithFileName_SetsMimeType()
    {
        // Arrange
        var title = "Test Document";
        var content = "This is test content.";
        var fileName = "test.pdf";

        var chunks = new List<TextChunk>
        {
            new TextChunk("This is test content.", 0, 5)
        };

        _textChunkerMock
            .Setup(c => c.ChunkText(content, It.IsAny<int>(), It.IsAny<int>()))
            .Returns(chunks);

        _documentRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Document doc, CancellationToken _) => doc);

        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<float[]> { new float[1536] });

        // Act
        var result = await _service.IngestDocumentAsync(title, content, fileName);

        // Assert
        Assert.Equal(fileName, result.FileName);
        Assert.Equal("application/pdf", result.MimeType);
    }

    [Fact]
    public async Task IngestDocumentAsync_WithEmptyTitle_ThrowsArgumentException()
    {
        // Arrange
        var title = "";
        var content = "Some content";

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.IngestDocumentAsync(title, content));
    }

    [Fact]
    public async Task IngestDocumentAsync_WithEmptyContent_ThrowsArgumentException()
    {
        // Arrange
        var title = "Test Title";
        var content = "";

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.IngestDocumentAsync(title, content));
    }

    [Fact]
    public async Task IngestDocumentAsync_ChunksDocument()
    {
        // Arrange
        var title = "Test Document";
        var content = "This is test content.";

        _textChunkerMock
            .Setup(c => c.ChunkText(content, It.IsAny<int>(), It.IsAny<int>()))
            .Returns(new List<TextChunk>
            {
                new TextChunk("This is test content.", 0, 5)
            });

        _documentRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Document doc, CancellationToken _) => doc);

        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<float[]> { new float[1536] });

        // Act
        await _service.IngestDocumentAsync(title, content);

        // Assert
        _textChunkerMock.Verify(
            c => c.ChunkText(content, It.IsAny<int>(), It.IsAny<int>()),
            Times.Once);
    }

    [Fact]
    public async Task IngestDocumentAsync_GeneratesEmbeddings()
    {
        // Arrange
        var title = "Test Document";
        var content = "This is test content.";

        var chunks = new List<TextChunk>
        {
            new TextChunk("Chunk 1", 0, 2),
            new TextChunk("Chunk 2", 1, 2)
        };

        _textChunkerMock
            .Setup(c => c.ChunkText(content, It.IsAny<int>(), It.IsAny<int>()))
            .Returns(chunks);

        _documentRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Document doc, CancellationToken _) => doc);

        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<float[]> { new float[1536], new float[1536] });

        // Act
        await _service.IngestDocumentAsync(title, content);

        // Assert
        _embeddingServiceMock.Verify(
            e => e.GenerateEmbeddingsAsync(
                It.Is<IEnumerable<string>>(texts => texts.Count() == 2),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task IngestDocumentAsync_StoresEmbeddings()
    {
        // Arrange
        var title = "Test Document";
        var content = "This is test content.";

        var chunks = new List<TextChunk>
        {
            new TextChunk("Chunk 1", 0, 2)
        };

        _textChunkerMock
            .Setup(c => c.ChunkText(content, It.IsAny<int>(), It.IsAny<int>()))
            .Returns(chunks);

        _documentRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Document doc, CancellationToken _) => doc);

        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<float[]> { new float[1536] });

        // Act
        await _service.IngestDocumentAsync(title, content);

        // Assert
        _vectorRepositoryMock.Verify(
            v => v.StoreEmbeddingAsync(It.IsAny<Guid>(), It.IsAny<float[]>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task IngestDocumentAsync_UpdatesStatusToReady()
    {
        // Arrange
        var title = "Test Document";
        var content = "This is test content.";

        var chunks = new List<TextChunk>
        {
            new TextChunk("This is test content.", 0, 5)
        };

        Document? updatedDocument = null;

        _textChunkerMock
            .Setup(c => c.ChunkText(content, It.IsAny<int>(), It.IsAny<int>()))
            .Returns(chunks);

        _documentRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Document doc, CancellationToken _) => doc);

        _documentRepositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .Callback<Document, CancellationToken>((doc, _) => updatedDocument = doc)
            .Returns(Task.CompletedTask);

        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<float[]> { new float[1536] });

        // Act
        var result = await _service.IngestDocumentAsync(title, content);

        // Assert
        Assert.Equal(DocumentStatus.Ready, result.Status);
    }

    [Fact]
    public async Task IngestTextAsync_DelegatesToIngestDocument()
    {
        // Arrange
        var title = "Test Document";
        var content = "This is test content.";

        var chunks = new List<TextChunk>
        {
            new TextChunk("This is test content.", 0, 5)
        };

        _textChunkerMock
            .Setup(c => c.ChunkText(content, It.IsAny<int>(), It.IsAny<int>()))
            .Returns(chunks);

        _documentRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Document doc, CancellationToken _) => doc);

        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<float[]> { new float[1536] });

        // Act
        var result = await _service.IngestTextAsync(title, content);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(title, result.Title);
        Assert.Equal("text/plain", result.MimeType);
    }
}
