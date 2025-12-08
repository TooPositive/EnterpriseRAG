using EnterpriseRAG.Core.Models;

namespace EnterpriseRAG.Core.Interfaces;

/// <summary>
/// Loader for ground truth test cases from external files.
/// </summary>
public interface IGroundTruthLoader
{
    /// <summary>
    /// Load ground truth test cases from the configured source.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of ground truth test cases.</returns>
    Task<List<GroundTruthItem>> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Load ground truth test cases from a specific file path.
    /// </summary>
    /// <param name="filePath">Path to the ground truth JSON file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of ground truth test cases.</returns>
    Task<List<GroundTruthItem>> LoadFromPathAsync(string filePath, CancellationToken cancellationToken = default);
}
