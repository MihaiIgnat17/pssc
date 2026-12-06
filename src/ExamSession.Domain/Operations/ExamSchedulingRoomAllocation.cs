using ExamSession.Domain.Common;
using ExamSession.Domain.Errors;
using ExamSession.Domain.States;
using ExamSession.Domain.ValueObjects;

namespace ExamSession.Domain.Operations;

// Create an AllocateRoom extension member on ExamScheduling.Validated, following the pattern from copilot-instructions.md
//
// This function transforms ExamScheduling.Validated to Result<ExamScheduling.RoomAllocated, AllocateRoomError>
// (a single error, not a list: the two failure reasons exclude each other)
//
// Dependencies (as function parameters):
// - IReadOnlyList<ExamHall> halls: All exam halls, with their capacity and existing bookings
//
// Business logic:
// - A hall is suitable if it has at least expectedStudents seats and is free for the whole exam
// - Take the first proposed date that has a suitable hall: the professor lists dates in order of preference
// - On that date take the smallest suitable hall, so larger ones stay available for larger exams
// - No hall large enough -> NoHallLargeEnough; large enough but all booked -> NoHallFree
public static class ExamSchedulingRoomAllocation
{
    extension(ExamScheduling.Validated exam)
    {
        public Result<ExamScheduling.RoomAllocated, AllocateRoomError> AllocateRoom(IReadOnlyList<ExamHall> halls)
        {
            // Ordered by number as well, so that the choice does not depend on the order of the input.
            IReadOnlyList<ExamHall> largeEnough =
            [
                .. halls
                    .Where(hall => hall.Capacity.Value >= exam.ExpectedStudents.Value)
                    .OrderBy(hall => hall.Capacity.Value)
                    .ThenBy(hall => hall.Number.Value, StringComparer.Ordinal),
            ];

            if (largeEnough.Count == 0)
            {
                return new AllocateRoomError.NoHallLargeEnough(exam.ExpectedStudents);
            }

            ExamScheduling.RoomAllocated? allocated = exam.ProposedDates
                .SelectMany(
                    date => largeEnough.Where(hall => hall.IsFree(date, exam.Duration)),
                    (date, hall) => new ExamScheduling.RoomAllocated(
                        exam.CourseCode, date, exam.Duration, exam.ExpectedStudents, hall.Number, hall.Capacity))
                .FirstOrDefault();

            return allocated is not null ? allocated : new AllocateRoomError.NoHallFree(exam.ProposedDates);
        }
    }
}
