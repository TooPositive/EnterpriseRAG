using System.Text.Json;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;

namespace EnterpriseRAG.AI.Services;

/// <summary>
/// Service for generating Generative UI payloads.
/// Creates JSON payloads that dictate what UI components should be rendered on the client.
/// </summary>
public class UIGenerator : IUIGenerator
{
    private readonly ILogger<UIGenerator> _logger;

    // Supported chart types for Chart.js
    private static readonly HashSet<string> SupportedChartTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "bar", "line", "pie", "doughnut", "radar", "polarArea"
    };

    // Default colors for chart datasets (matching Tailwind/PrimeNG palette)
    private static readonly string[] DefaultColors = new[]
    {
        "#3B82F6", // blue-500
        "#10B981", // emerald-500
        "#F59E0B", // amber-500
        "#EF4444", // red-500
        "#8B5CF6", // violet-500
        "#EC4899", // pink-500
        "#06B6D4", // cyan-500
        "#84CC16", // lime-500
    };

    public UIGenerator(ILogger<UIGenerator> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public GenerativeUIPayload? GenerateChartPayload(
        string chartType,
        string[] labels,
        Dictionary<string, double[]> datasets,
        string? title = null,
        List<UIAction>? actions = null)
    {
        if (string.IsNullOrWhiteSpace(chartType))
        {
            _logger.LogWarning("Chart type is required");
            return null;
        }

        if (!SupportedChartTypes.Contains(chartType))
        {
            _logger.LogWarning("Unsupported chart type: {ChartType}. Supported: {Supported}",
                chartType, string.Join(", ", SupportedChartTypes));
            return null;
        }

        if (labels == null || labels.Length == 0)
        {
            _logger.LogWarning("Labels are required for chart");
            return null;
        }

        if (datasets == null || datasets.Count == 0)
        {
            _logger.LogWarning("At least one dataset is required for chart");
            return null;
        }

        // Build Chart.js compatible data structure
        var chartData = new
        {
            type = chartType.ToLowerInvariant(),
            title = title,
            data = new
            {
                labels = labels,
                datasets = datasets.Select((kvp, index) => new
                {
                    label = kvp.Key,
                    data = kvp.Value,
                    backgroundColor = GetChartColors(chartType, index, kvp.Value.Length),
                    borderColor = DefaultColors[index % DefaultColors.Length],
                    borderWidth = 1
                }).ToArray()
            },
            options = new
            {
                responsive = true,
                maintainAspectRatio = false,
                plugins = new
                {
                    title = new
                    {
                        display = !string.IsNullOrEmpty(title),
                        text = title ?? string.Empty
                    },
                    legend = new
                    {
                        display = datasets.Count > 1 || IsPieType(chartType)
                    }
                }
            }
        };

        var jsonElement = JsonSerializer.SerializeToElement(chartData);

        _logger.LogInformation("Generated chart payload. Type: {ChartType}, Labels: {LabelCount}, Datasets: {DatasetCount}",
            chartType, labels.Length, datasets.Count);

        return new GenerativeUIPayload("chart", jsonElement, actions);
    }

    /// <inheritdoc />
    public GenerativeUIPayload? GenerateTablePayload(
        string[] columns,
        List<string[]> rows,
        string? title = null,
        List<UIAction>? actions = null)
    {
        if (columns == null || columns.Length == 0)
        {
            _logger.LogWarning("Columns are required for table");
            return null;
        }

        if (rows == null)
        {
            rows = new List<string[]>();
        }

        // Validate row lengths match column count
        foreach (var row in rows)
        {
            if (row.Length != columns.Length)
            {
                _logger.LogWarning("Row has {RowLength} cells but expected {ColumnCount} columns",
                    row.Length, columns.Length);
            }
        }

        var tableData = new
        {
            title = title,
            columns = columns.Select((col, index) => new
            {
                field = $"col{index}",
                header = col,
                sortable = true
            }).ToArray(),
            rows = rows.Select(row => row.Select((cell, index) => new
            {
                field = $"col{index}",
                value = cell
            }).ToDictionary(x => x.field, x => x.value)).ToArray(),
            totalRows = rows.Count
        };

        var jsonElement = JsonSerializer.SerializeToElement(tableData);

        _logger.LogInformation("Generated table payload. Columns: {ColumnCount}, Rows: {RowCount}",
            columns.Length, rows.Count);

        return new GenerativeUIPayload("table", jsonElement, actions);
    }

    /// <inheritdoc />
    public GenerativeUIPayload? GenerateCardsPayload(
        List<CardData> cards,
        List<UIAction>? actions = null)
    {
        if (cards == null || cards.Count == 0)
        {
            _logger.LogWarning("At least one card is required");
            return null;
        }

        var cardsData = new
        {
            cards = cards.Select(card => new
            {
                title = card.Title,
                subtitle = card.Subtitle,
                value = card.Value,
                icon = card.Icon,
                color = card.Color ?? DefaultColors[0],
                description = card.Description
            }).ToArray(),
            layout = cards.Count <= 2 ? "horizontal" : "grid"
        };

        var jsonElement = JsonSerializer.SerializeToElement(cardsData);

        _logger.LogInformation("Generated cards payload. Count: {CardCount}", cards.Count);

        return new GenerativeUIPayload("cards", jsonElement, actions);
    }

    /// <inheritdoc />
    public GenerativeUIPayload GenerateTextPayload(
        string content,
        string format = "markdown",
        List<UIAction>? actions = null)
    {
        var textData = new
        {
            content = content ?? string.Empty,
            format = format
        };

        var jsonElement = JsonSerializer.SerializeToElement(textData);

        _logger.LogInformation("Generated text payload. Format: {Format}, Length: {Length}",
            format, content?.Length ?? 0);

        return new GenerativeUIPayload("text", jsonElement, actions);
    }

    /// <inheritdoc />
    public GenerativeUIPayload? GenerateFormPayload(
        List<FormField> fields,
        UIAction submitAction,
        string? title = null)
    {
        if (fields == null || fields.Count == 0)
        {
            _logger.LogWarning("At least one field is required for form");
            return null;
        }

        if (submitAction == null)
        {
            _logger.LogWarning("Submit action is required for form");
            return null;
        }

        var formData = new
        {
            title = title,
            fields = fields.Select(field => new
            {
                name = field.Name,
                label = field.Label,
                type = field.Type,
                required = field.Required,
                placeholder = field.Placeholder,
                defaultValue = field.DefaultValue,
                options = field.Options
            }).ToArray(),
            submitAction = new
            {
                label = submitAction.Label,
                actionType = submitAction.ActionType,
                value = submitAction.Value
            }
        };

        var jsonElement = JsonSerializer.SerializeToElement(formData);

        _logger.LogInformation("Generated form payload. Fields: {FieldCount}", fields.Count);

        return new GenerativeUIPayload("form", jsonElement, new List<UIAction> { submitAction });
    }

    private static bool IsPieType(string chartType)
    {
        return chartType.Equals("pie", StringComparison.OrdinalIgnoreCase) ||
               chartType.Equals("doughnut", StringComparison.OrdinalIgnoreCase) ||
               chartType.Equals("polarArea", StringComparison.OrdinalIgnoreCase);
    }

    private static object GetChartColors(string chartType, int datasetIndex, int dataPointCount)
    {
        // For pie/doughnut charts, each segment needs its own color
        if (IsPieType(chartType))
        {
            return Enumerable.Range(0, dataPointCount)
                .Select(i => DefaultColors[i % DefaultColors.Length])
                .ToArray();
        }

        // For bar/line charts, use a single color per dataset with opacity
        var baseColor = DefaultColors[datasetIndex % DefaultColors.Length];
        return baseColor + "80"; // Add alpha for transparency
    }
}
