using System.Globalization;
using ExamSession.Domain.Common;

namespace ExamSession.Domain.ValueObjects;

// Create value object for ExamDate representing the local date and time at which an exam starts
// Validation rules:
// - Text format: yyyy-MM-dd HH:mm
// - Must be a real calendar date
// - Start time between 08:00 and 20:00 inclusive
// Valid examples: "2027-01-25 09:00", "2027-02-01 20:00"
// Invalid examples: "25.01.2027" (format), "2027-02-30 09:00" (no such day), "2027-01-25 07:59" (too early)
// Follow the pattern from copilot-instructions.md
public sealed record ExamDate
{
    public const string Format = "yyyy-MM-dd HH:mm";
    public static readonly TimeOnly EarliestStart = new(8, 0);
    public static readonly TimeOnly LatestStart = new(20, 0);

    public DateTime Start { get; private init => field = Normalize(value); }

    /// <summary>The calendar day, which the "at most 2 exams per day" rule is based on.</summary>
    public DateOnly Day => DateOnly.FromDateTime(Start);

    private ExamDate(DateTime start) => Start = start;

    // "Not in the past" is deliberately not checked here: it needs the clock, so it belongs in an operation.
    public static Result<ExamDate, ExamDateError> Create(DateTime start)
    {
        TimeOnly time = TimeOnly.FromDateTime(Normalize(start));
        return time >= EarliestStart && time <= LatestStart
            ? new ExamDate(start)
            : new ExamDateError.OutsideWorkingHours(time);
    }

    public static Result<ExamDate, ExamDateError> Parse(string? raw) =>
        DateTime.TryParseExact(raw, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime start)
            ? Create(start)
            : new ExamDateError.InvalidFormat(raw);

    public override string ToString() => Start.ToString(Format, CultureInfo.InvariantCulture);

    // Exams are scheduled to the minute, in the faculty's local time.
    private static DateTime Normalize(DateTime value) =>
        new(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, DateTimeKind.Unspecified);
}
