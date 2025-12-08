using System.ComponentModel;
using System.Text.Json;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace EnterpriseRAG.AI.Plugins;

/// <summary>
/// Semantic Kernel plugin for generating Generative UI payloads.
/// Allows the AI assistant to request specific UI components to be rendered.
/// </summary>
public class UIPlugin
{
    private readonly IUIGenerator _uiGenerator;
    private readonly ILogger<UIPlugin> _logger;

    // Store the last generated UI payload for use in chat response
    private GenerativeUIPayload? _lastGeneratedUI;

    public UIPlugin(
        IUIGenerator uiGenerator,
        ILogger<UIPlugin> logger)
    {
        _uiGenerator = uiGenerator ?? throw new ArgumentNullException(nameof(uiGenerator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets the UI payload generated in the last operation.
    /// </summary>
    public GenerativeUIPayload? LastGeneratedUI => _lastGeneratedUI;

    /// <summary>
    /// Clears the last generated UI payload.
    /// </summary>
    public void ClearLastGeneratedUI()
    {
        _lastGeneratedUI = null;
    }

    /// <summary>
    /// Display data as a chart. Use this when presenting numerical data that benefits from visualization.
    /// </summary>
    /// <param name="chartType">The type of chart: bar, line, pie, doughnut, radar, or polarArea.</param>
    /// <param name="labelsJson">JSON array of labels for the chart (e.g., ["Jan", "Feb", "Mar"]).</param>
    /// <param name="datasetsJson">JSON object of datasets where keys are series names and values are arrays of numbers (e.g., {"Sales": [100, 200, 150], "Costs": [80, 90, 70]}).</param>
    /// <param name="title">Optional title for the chart.</param>
    /// <returns>A confirmation message indicating the chart was prepared for display.</returns>
    [KernelFunction("show_chart")]
    [Description("Display data as a chart. Use this when the user asks for data visualization, sales trends, performance metrics, or any numerical comparison that benefits from graphical representation.")]
    public string ShowChart(
        [Description("The type of chart: bar (for comparisons), line (for trends), pie (for proportions), doughnut (for proportions with center), radar (for multi-dimensional), or polarArea")] string chartType,
        [Description("JSON array of labels for the x-axis or segments, e.g. [\"Jan\", \"Feb\", \"Mar\"]")] string labelsJson,
        [Description("JSON object where keys are dataset names and values are number arrays, e.g. {\"Revenue\": [100, 200, 150]}")] string datasetsJson,
        [Description("Optional title for the chart")] string? title = null)
    {
        _logger.LogInformation("UIPlugin generating chart. Type: {ChartType}, Title: {Title}",
            chartType, title ?? "none");

        try
        {
            var labels = JsonSerializer.Deserialize<string[]>(labelsJson);
            if (labels == null || labels.Length == 0)
            {
                return "Error: Invalid labels JSON array.";
            }

            var datasets = JsonSerializer.Deserialize<Dictionary<string, double[]>>(datasetsJson);
            if (datasets == null || datasets.Count == 0)
            {
                return "Error: Invalid datasets JSON object.";
            }

            var payload = _uiGenerator.GenerateChartPayload(chartType, labels, datasets, title);
            if (payload == null)
            {
                return $"Error: Could not generate {chartType} chart. Please verify the chart type and data format.";
            }

            _lastGeneratedUI = payload;

            return $"Chart prepared for display: {chartType} chart with {labels.Length} data points across {datasets.Count} dataset(s). Title: {title ?? "none"}.";
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse JSON in ShowChart");
            return "Error: Invalid JSON format in labels or datasets. Labels should be a string array, datasets should be an object with number arrays.";
        }
    }

    /// <summary>
    /// Display data in a table format. Use this when presenting structured data with multiple columns.
    /// </summary>
    /// <param name="columnsJson">JSON array of column headers (e.g., ["Name", "Date", "Amount"]).</param>
    /// <param name="rowsJson">JSON array of row arrays (e.g., [["John", "2024-01-01", "100"], ["Jane", "2024-01-02", "200"]]).</param>
    /// <param name="title">Optional title for the table.</param>
    /// <returns>A confirmation message indicating the table was prepared for display.</returns>
    [KernelFunction("show_table")]
    [Description("Display data in a table format. Use this when presenting structured data like lists, records, invoices, schedules, or any data with multiple columns and rows.")]
    public string ShowTable(
        [Description("JSON array of column headers, e.g. [\"Name\", \"Date\", \"Amount\"]")] string columnsJson,
        [Description("JSON array of row arrays, e.g. [[\"John\", \"2024-01-01\", \"100\"], [\"Jane\", \"2024-01-02\", \"200\"]]")] string rowsJson,
        [Description("Optional title for the table")] string? title = null)
    {
        _logger.LogInformation("UIPlugin generating table. Title: {Title}", title ?? "none");

        try
        {
            var columns = JsonSerializer.Deserialize<string[]>(columnsJson);
            if (columns == null || columns.Length == 0)
            {
                return "Error: Invalid columns JSON array.";
            }

            var rows = JsonSerializer.Deserialize<List<string[]>>(rowsJson);
            if (rows == null)
            {
                rows = new List<string[]>();
            }

            var payload = _uiGenerator.GenerateTablePayload(columns, rows, title);
            if (payload == null)
            {
                return "Error: Could not generate table. Please verify the data format.";
            }

            _lastGeneratedUI = payload;

            return $"Table prepared for display: {columns.Length} columns, {rows.Count} row(s). Title: {title ?? "none"}.";
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse JSON in ShowTable");
            return "Error: Invalid JSON format in columns or rows. Columns should be a string array, rows should be an array of string arrays.";
        }
    }

    /// <summary>
    /// Display data as cards. Use this when presenting summary information, KPIs, or highlight items.
    /// </summary>
    /// <param name="cardsJson">JSON array of card objects with title, value, and optional subtitle/icon properties.</param>
    /// <returns>A confirmation message indicating the cards were prepared for display.</returns>
    [KernelFunction("show_cards")]
    [Description("Display data as KPI cards. Use this for metrics, summary stats, or key figures. IMPORTANT: Each card MUST have a 'title' (metric name) and 'value' (the number or amount). Example: for Q4 KPIs, create cards like Total Revenue=$12.8M, NRR=118%, Deals Closed=47.")]
    public string ShowCards(
        [Description("JSON array where EACH object MUST have 'title' and 'value'. Example: [{\"title\":\"Total Revenue\",\"value\":\"$12.8M\",\"subtitle\":\"+34% YoY\"},{\"title\":\"NRR\",\"value\":\"118%\"},{\"title\":\"New Deals\",\"value\":\"47\"}]")] string cardsJson)
    {
        _logger.LogInformation("UIPlugin generating cards. Raw JSON: {CardsJson}", cardsJson);

        try
        {
            var cardObjects = JsonSerializer.Deserialize<List<CardJsonModel>>(cardsJson);
            if (cardObjects == null || cardObjects.Count == 0)
            {
                return "Error: Invalid cards JSON array.";
            }

            var cards = cardObjects.Select(c => new CardData(
                Title: c.Title ?? "Untitled",
                Subtitle: c.Subtitle,
                Value: c.Value ?? "",
                Icon: c.Icon,
                Color: c.Color,
                Description: c.Description
            )).ToList();

            var payload = _uiGenerator.GenerateCardsPayload(cards);
            if (payload == null)
            {
                return "Error: Could not generate cards. Please verify the data format.";
            }

            _lastGeneratedUI = payload;

            return $"Cards prepared for display: {cards.Count} card(s) with titles: {string.Join(", ", cards.Select(c => c.Title))}.";
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse JSON in ShowCards");
            return "Error: Invalid JSON format in cards. Expected an array of objects with title, value, and optional subtitle/icon properties.";
        }
    }

    /// <summary>
    /// Display formatted text content. Use this when presenting rich text, markdown, or formatted information.
    /// </summary>
    /// <param name="content">The text content to display (supports markdown formatting).</param>
    /// <param name="format">The format type: text, markdown, or html.</param>
    /// <returns>A confirmation message indicating the text was prepared for display.</returns>
    [KernelFunction("show_text")]
    [Description("Display formatted text content. Use this when you want to present information with rich formatting like headers, lists, bold, italic, code blocks, or links.")]
    public string ShowText(
        [Description("The text content to display (supports markdown formatting)")] string content,
        [Description("The format type: text, markdown, or html. Default is markdown.")] string format = "markdown")
    {
        _logger.LogInformation("UIPlugin generating text. Format: {Format}, Length: {Length}",
            format, content?.Length ?? 0);

        if (string.IsNullOrWhiteSpace(content))
        {
            return "Error: Content is required for text display.";
        }

        var payload = _uiGenerator.GenerateTextPayload(content, format);
        _lastGeneratedUI = payload;

        return $"Text prepared for display: {content.Length} characters in {format} format.";
    }

    // Internal model for deserializing card JSON (case-insensitive)
    private class CardJsonModel
    {
        [System.Text.Json.Serialization.JsonPropertyName("title")]
        public string? Title { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("subtitle")]
        public string? Subtitle { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("value")]
        public string? Value { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("icon")]
        public string? Icon { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("color")]
        public string? Color { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("description")]
        public string? Description { get; set; }
    }
}
