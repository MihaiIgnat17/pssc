using ExamSession.Domain.States;

namespace ExamSession.Domain.Operations;

// Create a Publish extension member on ExamScheduling.RoomAllocated, following the pattern from copilot-instructions.md
//
// This function transforms ExamScheduling.RoomAllocated to ExamScheduling.Published (total: cannot fail)
//
// Dependencies (as function parameters):
// - DateTimeOffset now: the moment of publishing, never read from the system clock here
//
// Business logic:
// - Keep the allocated date and room, and record when the exam was published
public static class ExamSchedulingPublishing
{
    extension(ExamScheduling.RoomAllocated exam)
    {
        public ExamScheduling.Published Publish(DateTimeOffset now) =>
            new(exam.CourseCode, exam.SelectedDate, exam.Duration, exam.ExpectedStudents, exam.Room, exam.RoomCapacity, now);
    }
}
