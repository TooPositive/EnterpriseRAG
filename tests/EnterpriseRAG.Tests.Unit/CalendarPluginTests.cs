using EnterpriseRAG.AI.Plugins;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseRAG.Tests.Unit;

public class CalendarPluginTests
{
    private readonly Mock<ICalendarService> _calendarServiceMock;
    private readonly Mock<ILogger<CalendarPlugin>> _loggerMock;
    private readonly CalendarPlugin _plugin;

    public CalendarPluginTests()
    {
        _calendarServiceMock = new Mock<ICalendarService>();
        _loggerMock = new Mock<ILogger<CalendarPlugin>>();

        _plugin = new CalendarPlugin(
            _calendarServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task ScheduleMeetingAsync_WithEmptyTitle_ReturnsError()
    {
        // Arrange
        var title = "";
        var startDateTime = "2024-01-15T14:00:00Z";

        // Act
        var result = await _plugin.ScheduleMeetingAsync(title, startDateTime);

        // Assert
        Assert.Contains("Meeting title is required", result);
    }

    [Fact]
    public async Task ScheduleMeetingAsync_WithEmptyStartTime_ReturnsError()
    {
        // Arrange
        var title = "Team Standup";
        var startDateTime = "";

        // Act
        var result = await _plugin.ScheduleMeetingAsync(title, startDateTime);

        // Assert
        Assert.Contains("Meeting start time is required", result);
    }

    [Fact]
    public async Task ScheduleMeetingAsync_WithInvalidDateTime_ReturnsError()
    {
        // Arrange
        var title = "Team Standup";
        var startDateTime = "not-a-date";

        // Act
        var result = await _plugin.ScheduleMeetingAsync(title, startDateTime);

        // Assert
        Assert.Contains("Could not parse", result);
    }

    [Fact]
    public async Task ScheduleMeetingAsync_WithValidInput_CallsCalendarService()
    {
        // Arrange
        var title = "Team Standup";
        var startDateTime = "2024-01-15T14:00:00Z";
        var durationMinutes = 60;
        var attendees = "alice@company.com, bob@company.com";

        var expectedMeeting = new Meeting(
            Id: "mtg-001",
            Title: title,
            Start: DateTime.Parse(startDateTime),
            End: DateTime.Parse(startDateTime).AddMinutes(durationMinutes),
            Attendees: new List<string> { "alice@company.com", "bob@company.com" },
            Status: "Confirmed");

        _calendarServiceMock
            .Setup(c => c.ScheduleMeetingAsync(
                title,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<List<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedMeeting);

        // Act
        await _plugin.ScheduleMeetingAsync(title, startDateTime, durationMinutes, attendees);

        // Assert
        _calendarServiceMock.Verify(
            c => c.ScheduleMeetingAsync(
                title,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.Is<List<string>>(l => l.Count == 2),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ScheduleMeetingAsync_OnSuccess_ReturnsConfirmation()
    {
        // Arrange
        var title = "Team Standup";
        var startDateTime = "2024-01-15T14:00:00Z";
        var meetingId = "mtg-123";

        var meeting = new Meeting(
            Id: meetingId,
            Title: title,
            Start: DateTime.Parse(startDateTime),
            End: DateTime.Parse(startDateTime).AddMinutes(60),
            Attendees: new List<string>(),
            Status: "Confirmed");

        _calendarServiceMock
            .Setup(c => c.ScheduleMeetingAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<List<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(meeting);

        // Act
        var result = await _plugin.ScheduleMeetingAsync(title, startDateTime);

        // Assert
        Assert.Contains("Meeting scheduled successfully", result);
        Assert.Contains(meetingId, result);
        Assert.Contains(title, result);
    }

    [Fact]
    public async Task GetUpcomingMeetingsAsync_WithNoMeetings_ReturnsNoMeetingsMessage()
    {
        // Arrange
        _calendarServiceMock
            .Setup(c => c.GetUpcomingAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Meeting>());

        // Act
        var result = await _plugin.GetUpcomingMeetingsAsync();

        // Assert
        Assert.Contains("no meetings scheduled", result.ToLower());
    }

    [Fact]
    public async Task GetUpcomingMeetingsAsync_WithMeetings_ReturnsFormattedList()
    {
        // Arrange
        var tomorrow = DateTime.UtcNow.Date.AddDays(1);
        var meetings = new List<Meeting>
        {
            new Meeting(
                Id: "mtg-001",
                Title: "Team Standup",
                Start: tomorrow.AddHours(9),
                End: tomorrow.AddHours(9).AddMinutes(30),
                Attendees: new List<string> { "alice@company.com" },
                Status: "Confirmed"),
            new Meeting(
                Id: "mtg-002",
                Title: "Project Review",
                Start: tomorrow.AddHours(14),
                End: tomorrow.AddHours(15),
                Attendees: new List<string>(),
                Status: "Tentative")
        };

        _calendarServiceMock
            .Setup(c => c.GetUpcomingAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(meetings);

        // Act
        var result = await _plugin.GetUpcomingMeetingsAsync();

        // Assert
        Assert.Contains("Team Standup", result);
        Assert.Contains("Project Review", result);
        Assert.Contains("mtg-001", result);
        Assert.Contains("mtg-002", result);
    }

    [Fact]
    public async Task GetUpcomingMeetingsAsync_LimitsDaysToMax()
    {
        // Arrange
        _calendarServiceMock
            .Setup(c => c.GetUpcomingAsync(30, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Meeting>());

        // Act
        await _plugin.GetUpcomingMeetingsAsync(days: 100); // Should be clamped to 30

        // Assert
        _calendarServiceMock.Verify(
            c => c.GetUpcomingAsync(30, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CancelMeetingAsync_WithEmptyId_ReturnsError()
    {
        // Arrange
        var meetingId = "";

        // Act
        var result = await _plugin.CancelMeetingAsync(meetingId);

        // Assert
        Assert.Contains("Meeting ID is required", result);
    }

    [Fact]
    public async Task CancelMeetingAsync_WithValidId_CallsCalendarService()
    {
        // Arrange
        var meetingId = "mtg-001";

        _calendarServiceMock
            .Setup(c => c.CancelMeetingAsync(meetingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await _plugin.CancelMeetingAsync(meetingId);

        // Assert
        _calendarServiceMock.Verify(
            c => c.CancelMeetingAsync(meetingId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CancelMeetingAsync_OnSuccess_ReturnsConfirmation()
    {
        // Arrange
        var meetingId = "mtg-001";

        _calendarServiceMock
            .Setup(c => c.CancelMeetingAsync(meetingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _plugin.CancelMeetingAsync(meetingId);

        // Assert
        Assert.Contains("cancelled successfully", result.ToLower());
        Assert.Contains(meetingId, result);
    }

    [Fact]
    public async Task CancelMeetingAsync_WhenMeetingNotFound_ReturnsNotFoundMessage()
    {
        // Arrange
        var meetingId = "non-existent";

        _calendarServiceMock
            .Setup(c => c.CancelMeetingAsync(meetingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _plugin.CancelMeetingAsync(meetingId);

        // Assert
        Assert.Contains("Could not find meeting", result);
    }

    [Fact]
    public void Constructor_WithNullCalendarService_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new CalendarPlugin(null!, _loggerMock.Object));
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new CalendarPlugin(_calendarServiceMock.Object, null!));
    }
}
