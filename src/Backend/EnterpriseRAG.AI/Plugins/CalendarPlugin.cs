using System.ComponentModel;
using System.Globalization;
using System.Text;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace EnterpriseRAG.AI.Plugins;

/// <summary>
/// Semantic Kernel plugin for calendar operations.
/// Provides meeting scheduling and calendar management to the AI assistant.
/// </summary>
public class CalendarPlugin
{
    private readonly ICalendarService _calendarService;
    private readonly ILogger<CalendarPlugin> _logger;

    public CalendarPlugin(
        ICalendarService calendarService,
        ILogger<CalendarPlugin> logger)
    {
        _calendarService = calendarService ?? throw new ArgumentNullException(nameof(calendarService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Schedule a new meeting.
    /// Use this function when the user wants to schedule, book, or create a meeting or appointment.
    /// </summary>
    /// <param name="title">The meeting title or subject.</param>
    /// <param name="startDateTime">The meeting start date and time (ISO 8601 format or natural language like "tomorrow at 2pm").</param>
    /// <param name="durationMinutes">The meeting duration in minutes (default: 60).</param>
    /// <param name="attendees">Comma-separated list of attendee email addresses.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Confirmation of the scheduled meeting.</returns>
    [KernelFunction("schedule_meeting")]
    [Description("Schedule a new meeting or appointment. Use this when the user wants to set up a meeting, book time, or create a calendar event.")]
    public async Task<string> ScheduleMeetingAsync(
        [Description("The meeting title or subject (e.g., 'Project Review', 'Team Standup')")] string title,
        [Description("The meeting start date and time in ISO 8601 format (e.g., '2024-01-15T14:00:00Z') or relative format (e.g., '2024-01-15 14:00')")] string startDateTime,
        [Description("Duration of the meeting in minutes (default: 60)")] int durationMinutes = 60,
        [Description("Comma-separated list of attendee email addresses (e.g., 'alice@company.com, bob@company.com')")] string attendees = "",
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return "Error: Meeting title is required.";
        }

        if (string.IsNullOrWhiteSpace(startDateTime))
        {
            return "Error: Meeting start time is required.";
        }

        // Parse the start time
        if (!TryParseDateTime(startDateTime, out var start))
        {
            return $"Error: Could not parse the date/time '{startDateTime}'. Please use ISO 8601 format (e.g., '2024-01-15T14:00:00Z').";
        }

        var end = start.AddMinutes(durationMinutes);

        // Parse attendees
        var attendeeList = string.IsNullOrWhiteSpace(attendees)
            ? new List<string>()
            : attendees.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        _logger.LogInformation(
            "Calendar plugin scheduling meeting '{Title}' at {Start} for {Duration} minutes with {AttendeeCount} attendees",
            title,
            start,
            durationMinutes,
            attendeeList.Count);

        try
        {
            var meeting = await _calendarService.ScheduleMeetingAsync(
                title,
                start,
                end,
                attendeeList,
                cancellationToken);

            return FormatMeetingConfirmation(meeting);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error scheduling meeting '{Title}'", title);
            return $"Error scheduling meeting: {ex.Message}";
        }
    }

    /// <summary>
    /// Get upcoming meetings from the calendar.
    /// Use this function when the user asks about their schedule, upcoming meetings, or what's on the calendar.
    /// </summary>
    /// <param name="days">Number of days to look ahead (default: 7).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A formatted list of upcoming meetings.</returns>
    [KernelFunction("get_upcoming_meetings")]
    [Description("Get upcoming meetings from the calendar. Use this when the user asks about their schedule, upcoming appointments, or what meetings they have.")]
    public async Task<string> GetUpcomingMeetingsAsync(
        [Description("Number of days to look ahead (default: 7, max: 30)")] int days = 7,
        CancellationToken cancellationToken = default)
    {
        // Limit to reasonable range
        days = Math.Clamp(days, 1, 30);

        _logger.LogInformation(
            "Calendar plugin retrieving upcoming meetings for {Days} days",
            days);

        try
        {
            var meetings = await _calendarService.GetUpcomingAsync(days, cancellationToken);

            if (meetings.Count == 0)
            {
                return $"You have no meetings scheduled in the next {days} day(s).";
            }

            return FormatMeetingList(meetings, days);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving upcoming meetings");
            return $"Error retrieving meetings: {ex.Message}";
        }
    }

    /// <summary>
    /// Cancel a scheduled meeting.
    /// Use this function when the user wants to cancel or remove a meeting from the calendar.
    /// </summary>
    /// <param name="meetingId">The ID of the meeting to cancel.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Confirmation of the cancellation.</returns>
    [KernelFunction("cancel_meeting")]
    [Description("Cancel a scheduled meeting. Use this when the user wants to cancel, remove, or delete a meeting.")]
    public async Task<string> CancelMeetingAsync(
        [Description("The meeting ID to cancel (e.g., 'mtg-001')")] string meetingId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(meetingId))
        {
            return "Error: Meeting ID is required. Use get_upcoming_meetings to see meeting IDs.";
        }

        _logger.LogInformation(
            "Calendar plugin canceling meeting {MeetingId}",
            meetingId);

        try
        {
            var success = await _calendarService.CancelMeetingAsync(meetingId, cancellationToken);

            if (success)
            {
                return $"Meeting {meetingId} has been cancelled successfully.";
            }
            else
            {
                return $"Could not find meeting with ID '{meetingId}'. Use get_upcoming_meetings to see available meetings.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error canceling meeting {MeetingId}", meetingId);
            return $"Error canceling meeting: {ex.Message}";
        }
    }

    private static bool TryParseDateTime(string input, out DateTime result)
    {
        // Try various formats
        var formats = new[]
        {
            "yyyy-MM-ddTHH:mm:ssZ",
            "yyyy-MM-ddTHH:mm:ss",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd HH:mm",
            "yyyy-MM-ddTHH:mm",
            "MM/dd/yyyy HH:mm",
            "dd/MM/yyyy HH:mm"
        };

        if (DateTime.TryParseExact(input, formats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out result))
        {
            return true;
        }

        // Fallback to general parsing
        return DateTime.TryParse(input, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out result);
    }

    private static string FormatMeetingConfirmation(Meeting meeting)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Meeting scheduled successfully!");
        sb.AppendLine();
        sb.AppendLine($"Meeting ID: {meeting.Id}");
        sb.AppendLine($"Title: {meeting.Title}");
        sb.AppendLine($"When: {meeting.Start:dddd, MMMM d, yyyy h:mm tt} - {meeting.End:h:mm tt}");
        sb.AppendLine($"Status: {meeting.Status}");

        if (meeting.Attendees.Count > 0)
        {
            sb.AppendLine($"Attendees: {string.Join(", ", meeting.Attendees)}");
        }

        return sb.ToString();
    }

    private static string FormatMeetingList(List<Meeting> meetings, int days)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Upcoming meetings in the next {days} day(s):");
        sb.AppendLine();

        var grouped = meetings.GroupBy(m => m.Start.Date);

        foreach (var dayGroup in grouped)
        {
            sb.AppendLine($"--- {dayGroup.Key:dddd, MMMM d, yyyy} ---");

            foreach (var meeting in dayGroup.OrderBy(m => m.Start))
            {
                sb.AppendLine($"  [{meeting.Id}] {meeting.Start:h:mm tt} - {meeting.End:h:mm tt}: {meeting.Title}");
                if (meeting.Attendees.Count > 0)
                {
                    sb.AppendLine($"    Attendees: {string.Join(", ", meeting.Attendees)}");
                }
                sb.AppendLine($"    Status: {meeting.Status}");
            }

            sb.AppendLine();
        }

        return sb.ToString();
    }
}
