namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Represents a calendar meeting.
/// </summary>
public record Meeting(
    string Id,
    string Title,
    DateTime Start,
    DateTime End,
    List<string> Attendees,
    string Status
);
