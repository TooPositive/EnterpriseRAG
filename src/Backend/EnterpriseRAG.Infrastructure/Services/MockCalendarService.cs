using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;

namespace EnterpriseRAG.Infrastructure.Services;

/// <summary>
/// Mock implementation of ICalendarService for development and testing.
/// Stores meetings in memory and provides mock data.
/// </summary>
public class MockCalendarService : ICalendarService
{
    private readonly ILogger<MockCalendarService> _logger;
    private readonly Dictionary<string, Meeting> _meetings = new();
    private readonly Random _random = new();

    public MockCalendarService(ILogger<MockCalendarService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        InitializeMockMeetings();
    }

    /// <summary>
    /// Initialize with some sample meetings for demo purposes.
    /// </summary>
    private void InitializeMockMeetings()
    {
        var tomorrow = DateTime.UtcNow.Date.AddDays(1);
        var dayAfter = DateTime.UtcNow.Date.AddDays(2);
        var nextWeek = DateTime.UtcNow.Date.AddDays(5);

        var sampleMeetings = new[]
        {
            new Meeting(
                Id: "mtg-001",
                Title: "Weekly Team Standup",
                Start: tomorrow.AddHours(9),
                End: tomorrow.AddHours(9).AddMinutes(30),
                Attendees: new List<string> { "alice@company.com", "bob@company.com", "charlie@company.com" },
                Status: "Confirmed"),
            new Meeting(
                Id: "mtg-002",
                Title: "Project Review",
                Start: tomorrow.AddHours(14),
                End: tomorrow.AddHours(15),
                Attendees: new List<string> { "manager@company.com", "alice@company.com" },
                Status: "Confirmed"),
            new Meeting(
                Id: "mtg-003",
                Title: "Client Demo - Enterprise RAG",
                Start: dayAfter.AddHours(10),
                End: dayAfter.AddHours(11),
                Attendees: new List<string> { "client@external.com", "sales@company.com" },
                Status: "Tentative"),
            new Meeting(
                Id: "mtg-004",
                Title: "Sprint Planning",
                Start: nextWeek.AddHours(10),
                End: nextWeek.AddHours(12),
                Attendees: new List<string> { "team@company.com" },
                Status: "Confirmed")
        };

        foreach (var meeting in sampleMeetings)
        {
            _meetings[meeting.Id] = meeting;
        }
    }

    /// <inheritdoc />
    public async Task<Meeting> ScheduleMeetingAsync(
        string title,
        DateTime start,
        DateTime end,
        List<string> attendees,
        CancellationToken cancellationToken = default)
    {
        // Simulate network delay
        await Task.Delay(_random.Next(100, 301), cancellationToken);

        var meetingId = $"mtg-{Guid.NewGuid():N}"[..12];
        var meeting = new Meeting(
            Id: meetingId,
            Title: title,
            Start: start,
            End: end,
            Attendees: attendees,
            Status: "Confirmed");

        _meetings[meetingId] = meeting;

        _logger.LogInformation(
            "[MOCK CALENDAR] Scheduled meeting '{Title}' (ID: {MeetingId}) from {Start} to {End} with {AttendeeCount} attendees",
            title,
            meetingId,
            start,
            end,
            attendees.Count);

        return meeting;
    }

    /// <inheritdoc />
    public async Task<List<Meeting>> GetUpcomingAsync(
        int days = 7,
        CancellationToken cancellationToken = default)
    {
        // Simulate network delay
        await Task.Delay(_random.Next(50, 151), cancellationToken);

        var now = DateTime.UtcNow;
        var cutoff = now.AddDays(days);

        var upcoming = _meetings.Values
            .Where(m => m.Start >= now && m.Start <= cutoff && m.Status != "Cancelled")
            .OrderBy(m => m.Start)
            .ToList();

        _logger.LogInformation(
            "[MOCK CALENDAR] Retrieved {Count} upcoming meetings in the next {Days} days",
            upcoming.Count,
            days);

        return upcoming;
    }

    /// <inheritdoc />
    public async Task<bool> CancelMeetingAsync(
        string meetingId,
        CancellationToken cancellationToken = default)
    {
        // Simulate network delay
        await Task.Delay(_random.Next(100, 201), cancellationToken);

        if (!_meetings.TryGetValue(meetingId, out var meeting))
        {
            _logger.LogWarning(
                "[MOCK CALENDAR] Attempted to cancel non-existent meeting: {MeetingId}",
                meetingId);
            return false;
        }

        // Update meeting status to Cancelled
        var cancelledMeeting = meeting with { Status = "Cancelled" };
        _meetings[meetingId] = cancelledMeeting;

        _logger.LogInformation(
            "[MOCK CALENDAR] Cancelled meeting '{Title}' (ID: {MeetingId})",
            meeting.Title,
            meetingId);

        return true;
    }
}
