using System.Text.Json;
using EnterpriseRAG.AI.Plugins;
using EnterpriseRAG.AI.Services;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseRAG.Tests.Unit;

public class UIPluginTests
{
    private readonly UIPlugin _plugin;
    private readonly Mock<IUIGenerator> _generatorMock;
    private readonly Mock<ILogger<UIPlugin>> _loggerMock;

    public UIPluginTests()
    {
        _loggerMock = new Mock<ILogger<UIPlugin>>();
        _generatorMock = new Mock<IUIGenerator>();
        _plugin = new UIPlugin(_generatorMock.Object, _loggerMock.Object);
    }

    #region ShowChart Tests

    [Fact]
    public void ShowChart_WithValidInput_CallsGenerator()
    {
        // Arrange
        var labelsJson = "[\"Jan\", \"Feb\", \"Mar\"]";
        var datasetsJson = "{\"Revenue\": [100, 200, 150]}";
        var expectedPayload = new GenerativeUIPayload("chart", JsonDocument.Parse("{}").RootElement, null);

        _generatorMock
            .Setup(g => g.GenerateChartPayload(
                "bar",
                It.IsAny<string[]>(),
                It.IsAny<Dictionary<string, double[]>>(),
                null,
                null))
            .Returns(expectedPayload);

        // Act
        var result = _plugin.ShowChart("bar", labelsJson, datasetsJson);

        // Assert
        Assert.Contains("Chart prepared for display", result);
        Assert.NotNull(_plugin.LastGeneratedUI);
    }

    [Fact]
    public void ShowChart_WithInvalidLabelsJson_ReturnsError()
    {
        // Arrange
        var invalidLabelsJson = "not valid json";
        var datasetsJson = "{\"Revenue\": [100, 200]}";

        // Act
        var result = _plugin.ShowChart("bar", invalidLabelsJson, datasetsJson);

        // Assert
        Assert.Contains("Error", result);
        Assert.Null(_plugin.LastGeneratedUI);
    }

    [Fact]
    public void ShowChart_WithInvalidDatasetsJson_ReturnsError()
    {
        // Arrange
        var labelsJson = "[\"A\", \"B\"]";
        var invalidDatasetsJson = "not valid json";

        // Act
        var result = _plugin.ShowChart("bar", labelsJson, invalidDatasetsJson);

        // Assert
        Assert.Contains("Error", result);
    }

    [Fact]
    public void ShowChart_WithEmptyLabels_ReturnsError()
    {
        // Arrange
        var emptyLabelsJson = "[]";
        var datasetsJson = "{\"Revenue\": [100]}";

        // Act
        var result = _plugin.ShowChart("bar", emptyLabelsJson, datasetsJson);

        // Assert
        Assert.Contains("Error", result);
    }

    [Fact]
    public void ShowChart_WithTitle_PassesTitleToGenerator()
    {
        // Arrange
        var labelsJson = "[\"A\"]";
        var datasetsJson = "{\"Data\": [1]}";
        var expectedPayload = new GenerativeUIPayload("chart", JsonDocument.Parse("{}").RootElement, null);

        _generatorMock
            .Setup(g => g.GenerateChartPayload(
                "bar",
                It.IsAny<string[]>(),
                It.IsAny<Dictionary<string, double[]>>(),
                "My Title",
                null))
            .Returns(expectedPayload);

        // Act
        var result = _plugin.ShowChart("bar", labelsJson, datasetsJson, "My Title");

        // Assert
        Assert.Contains("Title: My Title", result);
    }

    #endregion

    #region ShowTable Tests

    [Fact]
    public void ShowTable_WithValidInput_CallsGenerator()
    {
        // Arrange
        var columnsJson = "[\"Name\", \"Age\"]";
        var rowsJson = "[[\"John\", \"30\"], [\"Jane\", \"25\"]]";
        var expectedPayload = new GenerativeUIPayload("table", JsonDocument.Parse("{}").RootElement, null);

        _generatorMock
            .Setup(g => g.GenerateTablePayload(
                It.IsAny<string[]>(),
                It.IsAny<List<string[]>>(),
                null,
                null))
            .Returns(expectedPayload);

        // Act
        var result = _plugin.ShowTable(columnsJson, rowsJson);

        // Assert
        Assert.Contains("Table prepared for display", result);
        Assert.NotNull(_plugin.LastGeneratedUI);
    }

    [Fact]
    public void ShowTable_WithInvalidColumnsJson_ReturnsError()
    {
        // Arrange
        var invalidColumnsJson = "not valid";
        var rowsJson = "[[\"A\"]]";

        // Act
        var result = _plugin.ShowTable(invalidColumnsJson, rowsJson);

        // Assert
        Assert.Contains("Error", result);
    }

    [Fact]
    public void ShowTable_WithEmptyColumns_ReturnsError()
    {
        // Arrange
        var emptyColumnsJson = "[]";
        var rowsJson = "[]";

        // Act
        var result = _plugin.ShowTable(emptyColumnsJson, rowsJson);

        // Assert
        Assert.Contains("Error", result);
    }

    #endregion

    #region ShowCards Tests

    [Fact]
    public void ShowCards_WithValidInput_CallsGenerator()
    {
        // Arrange
        var cardsJson = "[{\"title\": \"Revenue\", \"value\": \"$1M\"}]";
        var expectedPayload = new GenerativeUIPayload("cards", JsonDocument.Parse("{}").RootElement, null);

        _generatorMock
            .Setup(g => g.GenerateCardsPayload(
                It.IsAny<List<CardData>>(),
                null))
            .Returns(expectedPayload);

        // Act
        var result = _plugin.ShowCards(cardsJson);

        // Assert
        Assert.Contains("Cards prepared for display", result);
        Assert.NotNull(_plugin.LastGeneratedUI);
    }

    [Fact]
    public void ShowCards_WithInvalidJson_ReturnsError()
    {
        // Arrange
        var invalidJson = "not valid json";

        // Act
        var result = _plugin.ShowCards(invalidJson);

        // Assert
        Assert.Contains("Error", result);
    }

    [Fact]
    public void ShowCards_WithEmptyArray_ReturnsError()
    {
        // Arrange
        var emptyJson = "[]";

        // Act
        var result = _plugin.ShowCards(emptyJson);

        // Assert
        Assert.Contains("Error", result);
    }

    [Fact]
    public void ShowCards_WithMultipleCards_ListsTitles()
    {
        // Arrange
        var cardsJson = "[{\"title\": \"Revenue\", \"value\": \"$1M\"}, {\"title\": \"Users\", \"value\": \"1000\"}]";
        var expectedPayload = new GenerativeUIPayload("cards", JsonDocument.Parse("{}").RootElement, null);

        _generatorMock
            .Setup(g => g.GenerateCardsPayload(
                It.IsAny<List<CardData>>(),
                null))
            .Returns(expectedPayload);

        // Act
        var result = _plugin.ShowCards(cardsJson);

        // Assert
        Assert.Contains("2 card(s)", result);
        Assert.Contains("titles:", result);
    }

    #endregion

    #region ShowText Tests

    [Fact]
    public void ShowText_WithValidInput_CallsGenerator()
    {
        // Arrange
        var content = "# Hello World";
        var expectedPayload = new GenerativeUIPayload("text", JsonDocument.Parse("{}").RootElement, null);

        _generatorMock
            .Setup(g => g.GenerateTextPayload(content, "markdown", null))
            .Returns(expectedPayload);

        // Act
        var result = _plugin.ShowText(content);

        // Assert
        Assert.Contains("Text prepared for display", result);
        Assert.NotNull(_plugin.LastGeneratedUI);
    }

    [Fact]
    public void ShowText_WithEmptyContent_ReturnsError()
    {
        // Act
        var result = _plugin.ShowText("");

        // Assert
        Assert.Contains("Error", result);
    }

    [Fact]
    public void ShowText_WithFormat_PassesFormatToGenerator()
    {
        // Arrange
        var content = "<h1>Hello</h1>";
        var expectedPayload = new GenerativeUIPayload("text", JsonDocument.Parse("{}").RootElement, null);

        _generatorMock
            .Setup(g => g.GenerateTextPayload(content, "html", null))
            .Returns(expectedPayload);

        // Act
        var result = _plugin.ShowText(content, "html");

        // Assert
        Assert.Contains("html format", result);
    }

    #endregion

    #region State Management Tests

    [Fact]
    public void ClearLastGeneratedUI_ResetsState()
    {
        // Arrange
        var cardsJson = "[{\"title\": \"Test\", \"value\": \"1\"}]";
        var expectedPayload = new GenerativeUIPayload("cards", JsonDocument.Parse("{}").RootElement, null);

        _generatorMock
            .Setup(g => g.GenerateCardsPayload(It.IsAny<List<CardData>>(), null))
            .Returns(expectedPayload);

        _plugin.ShowCards(cardsJson);
        Assert.NotNull(_plugin.LastGeneratedUI);

        // Act
        _plugin.ClearLastGeneratedUI();

        // Assert
        Assert.Null(_plugin.LastGeneratedUI);
    }

    [Fact]
    public void MultipleOperations_OnlyLastUIPayloadPreserved()
    {
        // Arrange
        var chartPayload = new GenerativeUIPayload("chart", JsonDocument.Parse("{\"type\":\"chart\"}").RootElement, null);
        var tablePayload = new GenerativeUIPayload("table", JsonDocument.Parse("{\"type\":\"table\"}").RootElement, null);

        _generatorMock
            .Setup(g => g.GenerateChartPayload(It.IsAny<string>(), It.IsAny<string[]>(), It.IsAny<Dictionary<string, double[]>>(), It.IsAny<string?>(), It.IsAny<List<UIAction>?>()))
            .Returns(chartPayload);

        _generatorMock
            .Setup(g => g.GenerateTablePayload(It.IsAny<string[]>(), It.IsAny<List<string[]>>(), It.IsAny<string?>(), It.IsAny<List<UIAction>?>()))
            .Returns(tablePayload);

        // Act
        _plugin.ShowChart("bar", "[\"A\"]", "{\"Data\": [1]}");
        _plugin.ShowTable("[\"Col\"]", "[]");

        // Assert
        Assert.Equal("table", _plugin.LastGeneratedUI?.Type);
    }

    #endregion
}
