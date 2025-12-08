using EnterpriseRAG.Core.Models;

namespace EnterpriseRAG.Core.Interfaces;

/// <summary>
/// Interface for calendar service operations.
/// </summary>
public interface ICalendarService
{
    /// <summary>
    /// Schedule a new meeting.
    /// </summary>
    /// <param name="title">Meeting title.</param>
    /// <param name="start">Meeting start time.</param>
    /// <param name="end">Meeting end time.</param>
    /// <param name="attendees">List of attendee email addresses.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The scheduled meeting.</returns>
    Task<Meeting> ScheduleMeetingAsync(
        string title,
        DateTime start,
        DateTime end,
        List<string> attendees,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get upcoming meetings within the specified number of days.
    /// </summary>
    /// <param name="days">Number of days to look ahead (default: 7).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of upcoming meetings.</returns>
    Task<List<Meeting>> GetUpcomingAsync(
        int days = 7,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancel a meeting by ID.
    /// </summary>
    /// <param name="meetingId">The meeting ID to cancel.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the meeting was canceled successfully.</returns>
    Task<bool> CancelMeetingAsync(
        string meetingId,
        CancellationToken cancellationToken = default);
}
