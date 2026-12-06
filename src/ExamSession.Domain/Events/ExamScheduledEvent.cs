using ExamSession.Domain.States;

namespace ExamSession.Domain.Events;

// Create ExamScheduledEvent, following the pattern from copilot-instructions.md
//
// Event (success only, no failure event): course, start, duration, room, room capacity, publishedAt
// Extension method ToEvent on ExamScheduling.Published: produces the event directly from the final state

/// <summary>
/// ExamenPlanificat: announces a scheduled exam to the other contexts.
/// Uses plain types, so that they do not depend on this context's value objects.
/// </summary>
public sealed record ExamScheduledEvent(
    string CourseCode,
    DateTime StartsAt,
    int DurationMinutes,
    string Room,
    int RoomCapacity,
    DateTimeOffset PublishedAt);

public static class ExamScheduledEventMapping
{
    extension(ExamScheduling.Published exam)
    {
        public ExamScheduledEvent ToEvent() => new(
            exam.CourseCode.Value,
            exam.SelectedDate.Start,
            exam.Duration.Minutes,
            exam.Room.Value,
            exam.RoomCapacity.Value,
            exam.PublishedAt);
    }
}
