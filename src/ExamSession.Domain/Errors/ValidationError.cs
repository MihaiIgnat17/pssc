using System.Diagnostics;
using System.Globalization;
using ExamSession.Domain.ValueObjects;

namespace ExamSession.Domain.Errors;

/// <summary>A reason why a proposed exam cannot be accepted.</summary>
public abstract record ValidationError
{
    private ValidationError() { }

    public sealed record InvalidCourseCode(CourseCodeError Error) : ValidationError;
    public sealed record CourseNotFound(CourseCode CourseCode) : ValidationError;
    public sealed record CourseEndDateUnknown(CourseCode CourseCode) : ValidationError;
    public sealed record InvalidExamDate(ExamDateError Error) : ValidationError;
    public sealed record ExamDateTooEarly(ExamDate Date, DateOnly EarliestDay) : ValidationError;
    public sealed record ExamDateInPast(ExamDate Date) : ValidationError;
    public sealed record DuplicateExamDate(ExamDate Date) : ValidationError;
    public sealed record InvalidDuration(DurationError Error) : ValidationError;
    public sealed record InvalidExpectedStudents(CapacityError Error) : ValidationError;

    public string ToMessage() => this switch
    {
        InvalidCourseCode e => e.Error.ToMessage(),
        CourseNotFound e => $"Cursul {e.CourseCode} nu există în catalog.",
        CourseEndDateUnknown e => $"Cursul {e.CourseCode} nu are o dată de încheiere stabilită.",
        InvalidExamDate e => e.Error.ToMessage(),
        ExamDateTooEarly e => string.Create(CultureInfo.InvariantCulture,
            $"Data {e.Date} este prea devreme: cea mai apropiată zi permisă este {e.EarliestDay:yyyy-MM-dd}."),
        ExamDateInPast e => $"Data {e.Date} a trecut deja.",
        DuplicateExamDate e => $"Data {e.Date} a fost propusă de mai multe ori.",
        InvalidDuration e => e.Error.ToMessage(),
        InvalidExpectedStudents e => e.Error.ToMessage(),
        _ => throw new UnreachableException(),
    };
}
