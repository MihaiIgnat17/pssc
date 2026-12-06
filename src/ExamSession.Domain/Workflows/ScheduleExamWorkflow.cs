using ExamSession.Domain.Commands;
using ExamSession.Domain.Common;
using ExamSession.Domain.Errors;
using ExamSession.Domain.Events;
using ExamSession.Domain.Operations;
using ExamSession.Domain.States;
using ExamSession.Domain.ValueObjects;

namespace ExamSession.Domain.Workflows;

// Create the ScheduleExamWorkflow pure core, following the pattern from copilot-instructions.md
//
// Input: ScheduleExamCommand containing: courseCode, proposedDate1/2/3, duration, expectedStudents
//
// Dependencies (as function parameters):
// - IReadOnlySet<CourseCode> existingCourses, IReadOnlyDictionary<CourseCode, DateTimeOffset> courseEndDates
// - IReadOnlyList<ExamHall> halls
// - DateTimeOffset now
//
// Pipeline steps:
// 1. Create ExamScheduling.Unvalidated from command data
// 2. .Validate(existingCourses, courseEndDates, now), errors mapped to ScheduleExamError.Validation
// 3. .Bind AllocateRoom(halls), error mapped to ScheduleExamError.RoomAllocation (Bind, not Map: it can fail)
// 4. .Map(allocated => allocated.Publish(now))
// 5. .Map(published => published.ToEvent())
//
// NO business logic in this function — only composition. Never catch exceptions here.
public static class ScheduleExamWorkflow
{
    public static Result<ExamScheduledEvent, ScheduleExamError> Publish(
        ScheduleExamCommand command,
        IReadOnlySet<CourseCode> existingCourses,
        IReadOnlyDictionary<CourseCode, DateTimeOffset> courseEndDates,
        IReadOnlyList<ExamHall> halls,
        DateTimeOffset now) =>
        new ExamScheduling.Unvalidated(
                command.CourseCode,
                command.ProposedDate1,
                command.ProposedDate2,
                command.ProposedDate3,
                command.Duration,
                command.ExpectedStudents)
            .Validate(existingCourses, courseEndDates, now)
            .MapError(errors => (ScheduleExamError)new ScheduleExamError.Validation(errors))
            .Bind(validated => validated.AllocateRoom(halls)
                .MapError(error => (ScheduleExamError)new ScheduleExamError.RoomAllocation(error)))
            .Map(allocated => allocated.Publish(now))
            .Map(published => published.ToEvent());
}
