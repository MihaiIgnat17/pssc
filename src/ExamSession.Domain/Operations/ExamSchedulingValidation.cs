using ExamSession.Domain.Common;
using ExamSession.Domain.Errors;
using ExamSession.Domain.States;
using ExamSession.Domain.ValueObjects;

namespace ExamSession.Domain.Operations;

// Create a Validate extension member on ExamScheduling.Unvalidated, following the pattern from copilot-instructions.md
//
// This function transforms ExamScheduling.Unvalidated to Result<ExamScheduling.Validated, IReadOnlyList<ValidationError>>
//
// Dependencies (as function parameters):
// - IReadOnlySet<CourseCode> existingCourses: Courses in the catalog
// - IReadOnlyDictionary<CourseCode, DateTimeOffset> courseEndDates: When each course ends, for date validation
// - DateTimeOffset now: The current time, to reject dates in the past
//
// Validation steps:
// 1. Parse courseCode string to CourseCode using Create
// 2. Ensure the parsed CourseCode exists in existingCourses and has an end date
// 3. Parse all three proposed dates to ExamDate
// 4. For each date, verify it's at least 7 days after the course's end date, in the future and not proposed twice
// 5. Parse duration string to Duration, expectedStudents string to Capacity
// 6. Combine all of the above with Result.Combine so every error is reported
// 7. On success, return ExamScheduling.Validated with all parsed value objects
public static class ExamSchedulingValidation
{
    public const int MinimumDaysAfterCourseEnd = 7;

    extension(ExamScheduling.Unvalidated exam)
    {
        /// <remarks>Exam dates are in local time, so course end dates and now must carry the faculty's UTC offset.</remarks>
        public Result<ExamScheduling.Validated, IReadOnlyList<ValidationError>> Validate(
            IReadOnlySet<CourseCode> existingCourses,
            IReadOnlyDictionary<CourseCode, DateTimeOffset> courseEndDates,
            DateTimeOffset now)
        {
            Result<CourseCode, ValidationError> course = CourseCode.Create(exam.CourseCode)
                .MapError(e => (ValidationError)new ValidationError.InvalidCourseCode(e))
                .Ensure(existingCourses.Contains, code => new ValidationError.CourseNotFound(code))
                .Ensure(courseEndDates.ContainsKey, code => new ValidationError.CourseEndDateUnknown(code));

            // Without a valid course there is no end date to compare with; the course error is reported instead.
            DateOnly? earliestDay = course.Match<DateOnly?>(
                code => DateOnly.FromDateTime(courseEndDates[code].DateTime).AddDays(MinimumDaysAfterCourseEnd),
                _ => null);

            return Result.Combine(
                course,
                ValidateDate(exam.ProposedDate1, earliestDay, now, previousDates: []),
                ValidateDate(exam.ProposedDate2, earliestDay, now, previousDates: [exam.ProposedDate1]),
                ValidateDate(exam.ProposedDate3, earliestDay, now, previousDates: [exam.ProposedDate1, exam.ProposedDate2]),
                Duration.Parse(exam.Duration).MapError(e => (ValidationError)new ValidationError.InvalidDuration(e)),
                Capacity.Parse(exam.ExpectedStudents).MapError(e => (ValidationError)new ValidationError.InvalidExpectedStudents(e)),
                (code, date1, date2, date3, duration, students) =>
                    new ExamScheduling.Validated(code, [date1, date2, date3], duration, students));
        }
    }

    // Comparing raw text is enough to find duplicates: ExamDate accepts a single text form for each date.
    private static Result<ExamDate, ValidationError> ValidateDate(
        string raw, DateOnly? earliestDay, DateTimeOffset now, IReadOnlyList<string> previousDates) =>
        ExamDate.Parse(raw)
            .MapError(e => (ValidationError)new ValidationError.InvalidExamDate(e))
            .Ensure(date => earliestDay is null || date.Day >= earliestDay,
                date => new ValidationError.ExamDateTooEarly(date, earliestDay.GetValueOrDefault()))
            .Ensure(date => date.Start > now.DateTime, date => new ValidationError.ExamDateInPast(date))
            .Ensure(_ => !previousDates.Contains(raw), date => new ValidationError.DuplicateExamDate(date));
}
