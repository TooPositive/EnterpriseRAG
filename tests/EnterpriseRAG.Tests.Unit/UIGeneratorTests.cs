using System.Text.Json;
using EnterpriseRAG.AI.Services;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseRAG.Tests.Unit;

public class UIGeneratorTests
{
    private readonly UIGenerator _generator;
    private readonly Mock<ILogger<UIGenerator>> _loggerMock;

    public UIGeneratorTests()
    {
        _loggerMock = new Mock<ILogger<UIGenerator>>();
        _generator = new UIGenerator(_loggerMock.Object);
    }

    #region Chart Tests

    [Fact]
    public void GenerateChartPayload_WithValidData_ReturnsPayload()
    {
        // Arrange
        var labels = new[] { "Jan", "Feb", "Mar" };
        var datasets = new Dictionary<string, double[]>
        {
            { "Revenue", new[] { 100.0, 200.0, 150.0 } }
        };

        // Act
        var result = _generator.GenerateChartPayload("bar", labels, datasets);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("chart", result.Type);
    }

    [Fact]
    public void GenerateChartPayload_WithTitle_IncludesTitle()
    {
        // Arrange
        var labels = new[] { "Jan", "Feb", "Mar" };
        var datasets = new Dictionary<string, double[]>
        {
            { "Revenue", new[] { 100.0, 200.0, 150.0 } }
        };

        // Act
        var result = _generator.GenerateChartPayload("bar", labels, datasets, "Sales Report");

        // Assert
        Assert.NotNull(result);
        var dataStr = result.Data.ToString();
        Assert.Contains("Sales Report", dataStr);
    }

    [Theory]
    [InlineData("bar")]
    [InlineData("line")]
    [InlineData("pie")]
    [InlineData("doughnut")]
    [InlineData("radar")]
    [InlineData("polarArea")]
    public void GenerateChartPayload_WithSupportedChartTypes_ReturnsPayload(string chartType)
    {
        // Arrange
        var labels = new[] { "A", "B", "C" };
        var datasets = new Dictionary<string, double[]>
        {
            { "Data", new[] { 1.0, 2.0, 3.0 } }
        };

        // Act
        var result = _generator.GenerateChartPayload(chartType, labels, datasets);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("chart", result.Type);
    }

    [Fact]
    public void GenerateChartPayload_WithUnsupportedChartType_ReturnsNull()
    {
        // Arrange
        var labels = new[] { "A", "B" };
        var datasets = new Dictionary<string, double[]>
        {
            { "Data", new[] { 1.0, 2.0 } }
        };

        // Act
        var result = _generator.GenerateChartPayload("scatter3d", labels, datasets);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GenerateChartPayload_WithEmptyLabels_ReturnsNull()
    {
        // Arrange
        var datasets = new Dictionary<string, double[]>
        {
            { "Data", new[] { 1.0, 2.0 } }
        };

        // Act
        var result = _generator.GenerateChartPayload("bar", Array.Empty<string>(), datasets);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GenerateChartPayload_WithEmptyDatasets_ReturnsNull()
    {
        // Arrange
        var labels = new[] { "A", "B" };
        var datasets = new Dictionary<string, double[]>();

        // Act
        var result = _generator.GenerateChartPayload("bar", labels, datasets);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GenerateChartPayload_WithMultipleDatasets_IncludesAll()
    {
        // Arrange
        var labels = new[] { "Q1", "Q2", "Q3", "Q4" };
        var datasets = new Dictionary<string, double[]>
        {
            { "Revenue", new[] { 100.0, 150.0, 200.0, 250.0 } },
            { "Costs", new[] { 80.0, 90.0, 100.0, 110.0 } }
        };

        // Act
        var result = _generator.GenerateChartPayload("bar", labels, datasets);

        // Assert
        Assert.NotNull(result);
        var dataStr = result.Data.ToString();
        Assert.Contains("Revenue", dataStr);
        Assert.Contains("Costs", dataStr);
    }

    #endregion

    #region Table Tests

    [Fact]
    public void GenerateTablePayload_WithValidData_ReturnsPayload()
    {
        // Arrange
        var columns = new[] { "Name", "Age", "City" };
        var rows = new List<string[]>
        {
            new[] { "John", "30", "NYC" },
            new[] { "Jane", "25", "LA" }
        };

        // Act
        var result = _generator.GenerateTablePayload(columns, rows);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("table", result.Type);
    }

    [Fact]
    public void GenerateTablePayload_WithTitle_IncludesTitle()
    {
        // Arrange
        var columns = new[] { "Product", "Price" };
        var rows = new List<string[]>
        {
            new[] { "Widget", "$10" }
        };

        // Act
        var result = _generator.GenerateTablePayload(columns, rows, "Product List");

        // Assert
        Assert.NotNull(result);
        var dataStr = result.Data.ToString();
        Assert.Contains("Product List", dataStr);
    }

    [Fact]
    public void GenerateTablePayload_WithEmptyColumns_ReturnsNull()
    {
        // Arrange
        var rows = new List<string[]>
        {
            new[] { "Data1", "Data2" }
        };

        // Act
        var result = _generator.GenerateTablePayload(Array.Empty<string>(), rows);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GenerateTablePayload_WithEmptyRows_ReturnsPayloadWithZeroRows()
    {
        // Arrange
        var columns = new[] { "Col1", "Col2" };
        var rows = new List<string[]>();

        // Act
        var result = _generator.GenerateTablePayload(columns, rows);

        // Assert
        Assert.NotNull(result);
        var dataStr = result.Data.ToString();
        Assert.Contains("\"totalRows\":0", dataStr);
    }

    #endregion

    #region Cards Tests

    [Fact]
    public void GenerateCardsPayload_WithValidData_ReturnsPayload()
    {
        // Arrange
        var cards = new List<CardData>
        {
            new CardData("Revenue", "+12%", "$1.2M"),
            new CardData("Users", "-5%", "45,230")
        };

        // Act
        var result = _generator.GenerateCardsPayload(cards);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("cards", result.Type);
    }

    [Fact]
    public void GenerateCardsPayload_WithEmptyCards_ReturnsNull()
    {
        // Arrange
        var cards = new List<CardData>();

        // Act
        var result = _generator.GenerateCardsPayload(cards);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GenerateCardsPayload_WithOptionalFields_IncludesAll()
    {
        // Arrange
        var cards = new List<CardData>
        {
            new CardData("KPI", "Subtitle", "100", "chart-icon", "#FF0000", "Description text")
        };

        // Act
        var result = _generator.GenerateCardsPayload(cards);

        // Assert
        Assert.NotNull(result);
        var dataStr = result.Data.ToString();
        Assert.Contains("chart-icon", dataStr);
        Assert.Contains("#FF0000", dataStr);
        Assert.Contains("Description text", dataStr);
    }

    #endregion

    #region Text Tests

    [Fact]
    public void GenerateTextPayload_WithContent_ReturnsPayload()
    {
        // Arrange
        var content = "# Hello World\n\nThis is **markdown** content.";

        // Act
        var result = _generator.GenerateTextPayload(content);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("text", result.Type);
    }

    [Fact]
    public void GenerateTextPayload_WithFormat_SetsFormat()
    {
        // Arrange
        var content = "<h1>Hello</h1>";

        // Act
        var result = _generator.GenerateTextPayload(content, "html");

        // Assert
        Assert.NotNull(result);
        var dataStr = result.Data.ToString();
        Assert.Contains("html", dataStr);
    }

    [Fact]
    public void GenerateTextPayload_WithEmptyContent_ReturnsPayload()
    {
        // Act
        var result = _generator.GenerateTextPayload("");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("text", result.Type);
    }

    #endregion

    #region Form Tests

    [Fact]
    public void GenerateFormPayload_WithValidData_ReturnsPayload()
    {
        // Arrange
        var fields = new List<FormField>
        {
            new FormField("email", "Email", "email", true, "Enter email"),
            new FormField("name", "Name", "text", true)
        };
        var submitAction = new UIAction("Submit", "function", "submitForm");

        // Act
        var result = _generator.GenerateFormPayload(fields, submitAction);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("form", result.Type);
    }

    [Fact]
    public void GenerateFormPayload_WithEmptyFields_ReturnsNull()
    {
        // Arrange
        var fields = new List<FormField>();
        var submitAction = new UIAction("Submit", "function", "submitForm");

        // Act
        var result = _generator.GenerateFormPayload(fields, submitAction);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GenerateFormPayload_WithNullSubmitAction_ReturnsNull()
    {
        // Arrange
        var fields = new List<FormField>
        {
            new FormField("name", "Name", "text")
        };

        // Act
        var result = _generator.GenerateFormPayload(fields, null!);

        // Assert
        Assert.Null(result);
    }

    #endregion

    #region Actions Tests

    [Fact]
    public void GenerateChartPayload_WithActions_IncludesActions()
    {
        // Arrange
        var labels = new[] { "A", "B" };
        var datasets = new Dictionary<string, double[]>
        {
            { "Data", new[] { 1.0, 2.0 } }
        };
        var actions = new List<UIAction>
        {
            new UIAction("View Details", "link", "/details"),
            new UIAction("Refresh", "function", "refresh()")
        };

        // Act
        var result = _generator.GenerateChartPayload("bar", labels, datasets, null, actions);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.Actions);
        Assert.Equal(2, result.Actions.Count);
        Assert.Contains(result.Actions, a => a.Label == "View Details");
        Assert.Contains(result.Actions, a => a.Label == "Refresh");
    }

    #endregion
}
