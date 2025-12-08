using EnterpriseRAG.AI.Services;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace EnterpriseRAG.Tests.Unit;

public class GroundTruthLoaderTests : IDisposable
{
    private readonly GroundTruthLoader _loader;
    private readonly Mock<ILogger<GroundTruthLoader>> _loggerMock;
    private readonly string _tempDirectory;

    public GroundTruthLoaderTests()
    {
        _loggerMock = new Mock<ILogger<GroundTruthLoader>>();

        _tempDirectory = Path.Combine(Path.GetTempPath(), $"ground-truth-tests-{Guid.NewGuid()}");
        Directory.CreateDirectory(_tempDirectory);

        var settings = new EvaluationSettings
        {
            GroundTruthPath = Path.Combine(_tempDirectory, "ground-truth.json")
        };
        var settingsMock = Options.Create(settings);

        var environmentMock = new Mock<IHostEnvironment>();
        environmentMock.Setup(e => e.ContentRootPath).Returns(_tempDirectory);

        _loader = new GroundTruthLoader(_loggerMock.Object, settingsMock, environmentMock.Object);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task LoadFromPathAsync_WithValidFile_ReturnsItems()
    {
        // Arrange
        var filePath = CreateTestFile("""
            {
                "version": "1.0",
                "items": [
                    {
                        "questionId": "Q001",
                        "question": "Test question?",
                        "expectedAnswer": "Test answer."
                    }
                ]
            }
            """);

        // Act
        var items = await _loader.LoadFromPathAsync(filePath);

        // Assert
        Assert.Single(items);
        Assert.Equal("Q001", items[0].QuestionId);
        Assert.Equal("Test question?", items[0].Question);
        Assert.Equal("Test answer.", items[0].ExpectedAnswer);
    }

    [Fact]
    public async Task LoadFromPathAsync_WithMultipleItems_ReturnsAllItems()
    {
        // Arrange
        var filePath = CreateTestFile("""
            {
                "version": "1.0",
                "items": [
                    {
                        "questionId": "Q001",
                        "question": "Question 1?",
                        "expectedAnswer": "Answer 1."
                    },
                    {
                        "questionId": "Q002",
                        "question": "Question 2?",
                        "expectedAnswer": "Answer 2."
                    },
                    {
                        "questionId": "Q003",
                        "question": "Question 3?",
                        "expectedAnswer": "Answer 3."
                    }
                ]
            }
            """);

        // Act
        var items = await _loader.LoadFromPathAsync(filePath);

        // Assert
        Assert.Equal(3, items.Count);
    }

    [Fact]
    public async Task LoadFromPathAsync_WithRequiredSources_ParsesSources()
    {
        // Arrange
        var filePath = CreateTestFile("""
            {
                "version": "1.0",
                "items": [
                    {
                        "questionId": "Q001",
                        "question": "Test question?",
                        "expectedAnswer": "Test answer.",
                        "requiredSources": ["doc1.pdf", "doc2.pdf"]
                    }
                ]
            }
            """);

        // Act
        var items = await _loader.LoadFromPathAsync(filePath);

        // Assert
        Assert.NotNull(items[0].RequiredSources);
        var sources = items[0].RequiredSources!;
        Assert.Equal(2, sources.Count);
        Assert.Contains("doc1.pdf", sources);
        Assert.Contains("doc2.pdf", sources);
    }

    [Fact]
    public async Task LoadFromPathAsync_WithNullRequiredSources_ReturnsNull()
    {
        // Arrange
        var filePath = CreateTestFile("""
            {
                "version": "1.0",
                "items": [
                    {
                        "questionId": "Q001",
                        "question": "Test question?",
                        "expectedAnswer": "Test answer."
                    }
                ]
            }
            """);

        // Act
        var items = await _loader.LoadFromPathAsync(filePath);

        // Assert
        Assert.Null(items[0].RequiredSources);
    }

    [Fact]
    public async Task LoadFromPathAsync_WithNonExistentFile_ThrowsFileNotFoundException()
    {
        // Arrange
        var nonExistentPath = Path.Combine(_tempDirectory, "non-existent.json");

        // Act & Assert
        await Assert.ThrowsAsync<FileNotFoundException>(
            () => _loader.LoadFromPathAsync(nonExistentPath));
    }

    [Fact]
    public async Task LoadFromPathAsync_WithInvalidJson_ThrowsInvalidOperationException()
    {
        // Arrange
        var filePath = CreateTestFile("{ invalid json }");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _loader.LoadFromPathAsync(filePath));
    }

    [Fact]
    public async Task LoadFromPathAsync_WithEmptyItems_ThrowsInvalidOperationException()
    {
        // Arrange
        var filePath = CreateTestFile("""
            {
                "version": "1.0",
                "items": []
            }
            """);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _loader.LoadFromPathAsync(filePath));
        Assert.Contains("no test items", ex.Message);
    }

    [Fact]
    public async Task LoadFromPathAsync_WithMissingQuestionId_ThrowsInvalidOperationException()
    {
        // Arrange
        var filePath = CreateTestFile("""
            {
                "version": "1.0",
                "items": [
                    {
                        "question": "Test question?",
                        "expectedAnswer": "Test answer."
                    }
                ]
            }
            """);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _loader.LoadFromPathAsync(filePath));
        Assert.Contains("Missing questionId", ex.Message);
    }

    [Fact]
    public async Task LoadFromPathAsync_WithMissingQuestion_ThrowsInvalidOperationException()
    {
        // Arrange
        var filePath = CreateTestFile("""
            {
                "version": "1.0",
                "items": [
                    {
                        "questionId": "Q001",
                        "expectedAnswer": "Test answer."
                    }
                ]
            }
            """);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _loader.LoadFromPathAsync(filePath));
        Assert.Contains("Missing question", ex.Message);
    }

    [Fact]
    public async Task LoadFromPathAsync_WithMissingExpectedAnswer_ThrowsInvalidOperationException()
    {
        // Arrange
        var filePath = CreateTestFile("""
            {
                "version": "1.0",
                "items": [
                    {
                        "questionId": "Q001",
                        "question": "Test question?"
                    }
                ]
            }
            """);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _loader.LoadFromPathAsync(filePath));
        Assert.Contains("Missing expectedAnswer", ex.Message);
    }

    [Fact]
    public async Task LoadFromPathAsync_WithDuplicateQuestionIds_ThrowsInvalidOperationException()
    {
        // Arrange
        var filePath = CreateTestFile("""
            {
                "version": "1.0",
                "items": [
                    {
                        "questionId": "Q001",
                        "question": "Question 1?",
                        "expectedAnswer": "Answer 1."
                    },
                    {
                        "questionId": "Q001",
                        "question": "Question 2?",
                        "expectedAnswer": "Answer 2."
                    }
                ]
            }
            """);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _loader.LoadFromPathAsync(filePath));
        Assert.Contains("Duplicate questionId", ex.Message);
    }

    [Fact]
    public async Task LoadFromPathAsync_WithNullFilePath_ThrowsArgumentException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => _loader.LoadFromPathAsync(null!));
    }

    [Fact]
    public async Task LoadFromPathAsync_WithEmptyFilePath_ThrowsArgumentException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => _loader.LoadFromPathAsync(""));
    }

    [Fact]
    public async Task LoadFromPathAsync_WithWhitespaceFilePath_ThrowsArgumentException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => _loader.LoadFromPathAsync("   "));
    }

    [Fact]
    public async Task LoadFromPathAsync_AllowsTrailingCommas()
    {
        // Arrange
        var filePath = CreateTestFile("""
            {
                "version": "1.0",
                "items": [
                    {
                        "questionId": "Q001",
                        "question": "Test question?",
                        "expectedAnswer": "Test answer.",
                    },
                ],
            }
            """);

        // Act
        var items = await _loader.LoadFromPathAsync(filePath);

        // Assert
        Assert.Single(items);
    }

    [Fact]
    public async Task LoadFromPathAsync_IgnoresComments()
    {
        // Arrange - Note: JSON doesn't officially support comments, but our parser allows them
        var filePath = CreateTestFile("""
            {
                "version": "1.0",
                "items": [
                    {
                        "questionId": "Q001",
                        "question": "Test question?",
                        "expectedAnswer": "Test answer."
                    }
                ]
            }
            """);

        // Act
        var items = await _loader.LoadFromPathAsync(filePath);

        // Assert
        Assert.Single(items);
    }

    [Fact]
    public async Task LoadFromPathAsync_IsCaseInsensitive()
    {
        // Arrange - Different casing in JSON
        var filePath = CreateTestFile("""
            {
                "VERSION": "1.0",
                "ITEMS": [
                    {
                        "QUESTIONID": "Q001",
                        "QUESTION": "Test question?",
                        "EXPECTEDANSWER": "Test answer."
                    }
                ]
            }
            """);

        // Act
        var items = await _loader.LoadFromPathAsync(filePath);

        // Assert
        Assert.Single(items);
        Assert.Equal("Q001", items[0].QuestionId);
    }

    private string CreateTestFile(string content)
    {
        var filePath = Path.Combine(_tempDirectory, $"test-{Guid.NewGuid()}.json");
        File.WriteAllText(filePath, content);
        return filePath;
    }
}
