using System.Diagnostics;
using ExamSession.Domain.ValueObjects;

namespace ExamSession.Domain.States;

// Create entity states for ExamScheduling following the pattern from copilot-instructions.md
//
// State flow (no Invalid state: a failed transition is a Result error, not a state):
// ExamScheduling.Unvalidated → ExamScheduling.Validated → ExamScheduling.RoomAllocated → ExamScheduling.Published
//
// States needed:
// 1. Unvalidated: raw strings: courseCode, proposedDate1/2/3, duration, expectedStudents
// 2. Validated: courseCode (CourseCode), proposedDates (IReadOnlyList<ExamDate>), duration (Duration), expectedStudents (Capacity)
// 3. RoomAllocated: courseCode, selectedDate (ExamDate), duration, expectedStudents, room (RoomNumber), roomCapacity (Capacity)
// 4. Published: all of the above plus publishedAt (DateTimeOffset)
//
// Provide a Match<TResult> fold. Use IReadOnlyList<T> for collections.

/// <summary>The scheduling of one exam, from the professor's proposal to the published date and room.</summary>
public abstract record ExamScheduling
{
    private ExamScheduling() { }

    public sealed record Unvalidated(
        string CourseCode,
        string ProposedDate1,
        string ProposedDate2,
        string ProposedDate3,
        string Duration,
        string ExpectedStudents) : ExamScheduling;

    public sealed record Validated(
        CourseCode CourseCode,
        IReadOnlyList<ExamDate> ProposedDates,
        Duration Duration,
        Capacity ExpectedStudents) : ExamScheduling;

    public sealed record RoomAllocated(
        CourseCode CourseCode,
        ExamDate SelectedDate,
        Duration Duration,
        Capacity ExpectedStudents,
        RoomNumber Room,
        Capacity RoomCapacity) : ExamScheduling;

    // Carries ExpectedStudents, not enrolled ones: enrollment opens only after the exam is published.
    public sealed record Published(
        CourseCode CourseCode,
        ExamDate SelectedDate,
        Duration Duration,
        Capacity ExpectedStudents,
        RoomNumber Room,
        Capacity RoomCapacity,
        DateTimeOffset PublishedAt) : ExamScheduling;

    public TResult Match<TResult>(
        Func<Unvalidated, TResult> unvalidated,
        Func<Validated, TResult> validated,
        Func<RoomAllocated, TResult> roomAllocated,
        Func<Published, TResult> published) => this switch
        {
            Unvalidated e => unvalidated(e),
            Validated e => validated(e),
            RoomAllocated e => roomAllocated(e),
            Published e => published(e),
            _ => throw new UnreachableException(),
        };
}
