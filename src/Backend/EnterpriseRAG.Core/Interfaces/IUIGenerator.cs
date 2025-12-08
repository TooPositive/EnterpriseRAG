using EnterpriseRAG.Core.Models;

namespace EnterpriseRAG.Core.Interfaces;

/// <summary>
/// Interface for generating Generative UI payloads.
/// The backend dictates what UI components should be rendered on the client.
/// </summary>
public interface IUIGenerator
{
    /// <summary>
    /// Generate a chart payload compatible with Chart.js format.
    /// </summary>
    /// <param name="chartType">The type of chart (bar, line, pie, doughnut, radar, polarArea).</param>
    /// <param name="labels">Array of labels for the x-axis or segments.</param>
    /// <param name="datasets">Dictionary of dataset name to values.</param>
    /// <param name="title">Optional chart title.</param>
    /// <param name="actions">Optional list of actions for the UI.</param>
    /// <returns>A GenerativeUIPayload for chart rendering, or null if invalid input.</returns>
    GenerativeUIPayload? GenerateChartPayload(
        string chartType,
        string[] labels,
        Dictionary<string, double[]> datasets,
        string? title = null,
        List<UIAction>? actions = null);

    /// <summary>
    /// Generate a table payload for tabular data display.
    /// </summary>
    /// <param name="columns">Array of column headers.</param>
    /// <param name="rows">List of row data (each row is an array of cell values).</param>
    /// <param name="title">Optional table title.</param>
    /// <param name="actions">Optional list of actions for the UI.</param>
    /// <returns>A GenerativeUIPayload for table rendering, or null if invalid input.</returns>
    GenerativeUIPayload? GenerateTablePayload(
        string[] columns,
        List<string[]> rows,
        string? title = null,
        List<UIAction>? actions = null);

    /// <summary>
    /// Generate a cards payload for displaying multiple card items.
    /// </summary>
    /// <param name="cards">List of card data to display.</param>
    /// <param name="actions">Optional list of actions for the UI.</param>
    /// <returns>A GenerativeUIPayload for cards rendering, or null if invalid input.</returns>
    GenerativeUIPayload? GenerateCardsPayload(
        List<CardData> cards,
        List<UIAction>? actions = null);

    /// <summary>
    /// Generate a text payload for rich text content.
    /// </summary>
    /// <param name="content">The text content (supports markdown).</param>
    /// <param name="format">Optional format hint (text, markdown, html).</param>
    /// <param name="actions">Optional list of actions for the UI.</param>
    /// <returns>A GenerativeUIPayload for text rendering.</returns>
    GenerativeUIPayload GenerateTextPayload(
        string content,
        string format = "markdown",
        List<UIAction>? actions = null);

    /// <summary>
    /// Generate a form payload for user input collection.
    /// </summary>
    /// <param name="fields">List of form fields to display.</param>
    /// <param name="submitAction">The action to perform on form submission.</param>
    /// <param name="title">Optional form title.</param>
    /// <returns>A GenerativeUIPayload for form rendering, or null if invalid input.</returns>
    GenerativeUIPayload? GenerateFormPayload(
        List<FormField> fields,
        UIAction submitAction,
        string? title = null);
}

/// <summary>
/// Data model for a card item in the Generative UI.
/// </summary>
public record CardData(
    string Title,
    string? Subtitle,
    string Value,
    string? Icon = null,
    string? Color = null,
    string? Description = null);

/// <summary>
/// Data model for a form field in the Generative UI.
/// </summary>
public record FormField(
    string Name,
    string Label,
    string Type,  // "text" | "email" | "number" | "date" | "select" | "textarea"
    bool Required = false,
    string? Placeholder = null,
    string? DefaultValue = null,
    List<string>? Options = null  // For select type
);
