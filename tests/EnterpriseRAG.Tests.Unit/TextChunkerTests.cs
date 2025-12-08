using EnterpriseRAG.AI.Services;
using EnterpriseRAG.Core.Interfaces;

namespace EnterpriseRAG.Tests.Unit;

public class TextChunkerTests
{
    private readonly ITextChunker _chunker;

    public TextChunkerTests()
    {
        _chunker = new TextChunker();
    }

    [Fact]
    public void ChunkText_EmptyText_ReturnsEmptyList()
    {
        // Arrange
        var text = "";

        // Act
        var chunks = _chunker.ChunkText(text);

        // Assert
        Assert.Empty(chunks);
    }

    [Fact]
    public void ChunkText_WhitespaceText_ReturnsEmptyList()
    {
        // Arrange
        var text = "   \n\t   ";

        // Act
        var chunks = _chunker.ChunkText(text);

        // Assert
        Assert.Empty(chunks);
    }

    [Fact]
    public void ChunkText_ShortText_ReturnsSingleChunk()
    {
        // Arrange
        var text = "This is a short document.";

        // Act
        var chunks = _chunker.ChunkText(text);

        // Assert
        Assert.Single(chunks);
        Assert.Equal(text, chunks[0].Content);
        Assert.Equal(0, chunks[0].Index);
    }

    [Fact]
    public void ChunkText_LongText_ReturnsMultipleChunks()
    {
        // Arrange - Create text longer than 500 tokens (about 2000 characters)
        var sentences = new List<string>();
        for (int i = 0; i < 50; i++)
        {
            sentences.Add($"This is sentence number {i} in our test document. ");
        }
        var text = string.Concat(sentences);

        // Act
        var chunks = _chunker.ChunkText(text, maxTokensPerChunk: 100, overlapTokens: 10);

        // Assert
        Assert.True(chunks.Count > 1, "Should produce multiple chunks for long text");

        // Verify indices are sequential
        for (int i = 0; i < chunks.Count; i++)
        {
            Assert.Equal(i, chunks[i].Index);
        }
    }

    [Fact]
    public void ChunkText_PreservesSentenceBoundaries()
    {
        // Arrange
        var text = "First sentence. Second sentence. Third sentence. Fourth sentence. Fifth sentence.";

        // Act
        var chunks = _chunker.ChunkText(text, maxTokensPerChunk: 20, overlapTokens: 5);

        // Assert
        foreach (var chunk in chunks)
        {
            // Each chunk should end with a sentence ending or be the last chunk
            var trimmed = chunk.Content.TrimEnd();
            var endsWithPunctuation = trimmed.EndsWith('.') || trimmed.EndsWith('!') || trimmed.EndsWith('?');
            var isLastChunk = chunk.Index == chunks.Count - 1;

            Assert.True(endsWithPunctuation || isLastChunk,
                $"Chunk {chunk.Index} should end with punctuation: {chunk.Content}");
        }
    }

    [Fact]
    public void ChunkText_EstimatesTokenCount()
    {
        // Arrange
        var text = "This is a test document with some words.";

        // Act
        var chunks = _chunker.ChunkText(text);

        // Assert
        Assert.Single(chunks);
        Assert.True(chunks[0].TokenCount > 0);
        // Roughly 4 characters per token
        var expectedTokens = (int)Math.Ceiling(text.Length / 4.0);
        Assert.Equal(expectedTokens, chunks[0].TokenCount);
    }

    [Fact]
    public void ChunkText_HandlesNewlines()
    {
        // Arrange
        var text = "First paragraph.\n\nSecond paragraph.\n\nThird paragraph.";

        // Act
        var chunks = _chunker.ChunkText(text);

        // Assert
        Assert.NotEmpty(chunks);
        // Newlines should be treated as sentence boundaries
    }

    [Fact]
    public void ChunkText_WithCustomParameters_RespectsLimits()
    {
        // Arrange
        var text = string.Concat(Enumerable.Repeat("Word ", 500)); // 2500 characters

        // Act - Small chunk size
        var chunks = _chunker.ChunkText(text, maxTokensPerChunk: 50, overlapTokens: 5);

        // Assert - Each chunk should be roughly within limits
        foreach (var chunk in chunks)
        {
            // Allow some margin for sentence boundaries
            Assert.True(chunk.Content.Length <= 250,
                $"Chunk content length {chunk.Content.Length} exceeds expected maximum");
        }
    }

    [Fact]
    public void ChunkText_HandlesVeryLongSentences()
    {
        // Arrange - One very long sentence
        var text = string.Concat(Enumerable.Repeat("word ", 1000)).Trim() + ".";

        // Act
        var chunks = _chunker.ChunkText(text, maxTokensPerChunk: 100, overlapTokens: 10);

        // Assert - Should split the long sentence into multiple chunks
        Assert.True(chunks.Count > 1, "Very long sentence should be split into multiple chunks");
    }
}
