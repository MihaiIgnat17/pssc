using System.Globalization;
using ExamSession.Domain.Common;

namespace ExamSession.Domain.ValueObjects;

// Create value object for Duration representing the length of an exam in minutes
// Validation rules:
// - Whole number of minutes, digits only
// - Between 30 and 240 inclusive
// Valid examples: "30", "120", "240"
// Invalid examples: "29" (too short), "241" (too long), "2h" (not a number), ""
// Follow the pattern from copilot-instructions.md
public sealed record Duration
{
    public const int Minimum = 30;
    public const int Maximum = 240;

    public int Minutes { get; }

    private Duration(int minutes) => Minutes = minutes;

    public static Result<Duration, DurationError> Create(int minutes) =>
        minutes is >= Minimum and <= Maximum ? new Duration(minutes) : new DurationError.OutOfRange(minutes);

    public static Result<Duration, DurationError> Parse(string? raw) =>
        int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out int minutes)
            ? Create(minutes)
            : new DurationError.NotANumber(raw);

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Minutes} min");
}
