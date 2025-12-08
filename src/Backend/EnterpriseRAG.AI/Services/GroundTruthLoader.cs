using System.Text.Json;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseRAG.AI.Services;

/// <summary>
/// Loads ground truth test cases from JSON files.
/// Uses configuration-based path resolution for production quality.
/// </summary>
public class GroundTruthLoader : IGroundTruthLoader
{
    private readonly ILogger<GroundTruthLoader> _logger;
    private readonly EvaluationSettings _settings;
    private readonly string _contentRootPath;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    public GroundTruthLoader(
        ILogger<GroundTruthLoader> logger,
        IOptions<EvaluationSettings> settings,
        IHostEnvironment environment)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        _contentRootPath = environment?.ContentRootPath ?? throw new ArgumentNullException(nameof(environment));
    }

    /// <summary>
    /// Load ground truth from the configured file path.
    /// </summary>
    public Task<List<GroundTruthItem>> LoadAsync(CancellationToken cancellationToken = default)
    {
        var resolvedPath = ResolvePath(_settings.GroundTruthPath);
        return LoadFromPathAsync(resolvedPath, cancellationToken);
    }

    /// <summary>
    /// Load ground truth from a specific file path.
    /// </summary>
    public async Task<List<GroundTruthItem>> LoadFromPathAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path cannot be null or empty", nameof(filePath));
        }

        var resolvedPath = ResolvePath(filePath);
        _logger.LogInformation("Loading ground truth from: {FilePath}", resolvedPath);

        if (!File.Exists(resolvedPath))
        {
            _logger.LogError("Ground truth file not found: {FilePath}", resolvedPath);
            throw new FileNotFoundException($"Ground truth file not found: {resolvedPath}", resolvedPath);
        }

        try
        {
            var jsonContent = await File.ReadAllTextAsync(resolvedPath, cancellationToken);
            var groundTruthFile = JsonSerializer.Deserialize<GroundTruthFile>(jsonContent, JsonOptions);

            if (groundTruthFile == null)
            {
                throw new InvalidOperationException("Failed to deserialize ground truth file");
            }

            ValidateGroundTruth(groundTruthFile);

            _logger.LogInformation(
                "Loaded {Count} ground truth items from version {Version}",
                groundTruthFile.Items.Count,
                groundTruthFile.Version);

            return groundTruthFile.Items;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Invalid JSON in ground truth file: {FilePath}", resolvedPath);
            throw new InvalidOperationException($"Invalid JSON in ground truth file: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Resolves a path relative to the content root, or returns absolute paths unchanged.
    /// Handles paths that may be relative from solution root during development.
    /// </summary>
    private string ResolvePath(string path)
    {
        if (Path.IsPathRooted(path))
        {
            return path;
        }

        // First try relative to content root (Api project directory)
        var contentRootRelative = Path.GetFullPath(Path.Combine(_contentRootPath, path));
        if (File.Exists(contentRootRelative))
        {
            return contentRootRelative;
        }

        // Try relative to solution root (3 levels up from Api project)
        var solutionRoot = Path.GetFullPath(Path.Combine(_contentRootPath, "..", "..", ".."));
        var solutionRootRelative = Path.GetFullPath(Path.Combine(solutionRoot, path));
        if (File.Exists(solutionRootRelative))
        {
            _logger.LogDebug("Resolved path relative to solution root: {Path}", solutionRootRelative);
            return solutionRootRelative;
        }

        // Return content root relative path (will trigger FileNotFoundException with clear message)
        return contentRootRelative;
    }

    /// <summary>
    /// Validate the ground truth file contents.
    /// </summary>
    private void ValidateGroundTruth(GroundTruthFile file)
    {
        if (string.IsNullOrWhiteSpace(file.Version))
        {
            _logger.LogWarning("Ground truth file has no version specified");
        }

        if (file.Items == null || file.Items.Count == 0)
        {
            throw new InvalidOperationException("Ground truth file contains no test items");
        }

        var questionIds = new HashSet<string>();
        var errors = new List<string>();

        for (int i = 0; i < file.Items.Count; i++)
        {
            var item = file.Items[i];

            if (string.IsNullOrWhiteSpace(item.QuestionId))
            {
                errors.Add($"Item {i}: Missing questionId");
            }
            else if (!questionIds.Add(item.QuestionId))
            {
                errors.Add($"Item {i}: Duplicate questionId '{item.QuestionId}'");
            }

            if (string.IsNullOrWhiteSpace(item.Question))
            {
                errors.Add($"Item {i} ({item.QuestionId}): Missing question");
            }

            if (string.IsNullOrWhiteSpace(item.ExpectedAnswer))
            {
                errors.Add($"Item {i} ({item.QuestionId}): Missing expectedAnswer");
            }
        }

        if (errors.Count > 0)
        {
            var errorMessage = $"Ground truth validation failed:\n{string.Join("\n", errors)}";
            _logger.LogError(errorMessage);
            throw new InvalidOperationException(errorMessage);
        }

        _logger.LogDebug("Ground truth validation passed for {Count} items", file.Items.Count);
    }
}
