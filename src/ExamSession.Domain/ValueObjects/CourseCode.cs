using System.Text.RegularExpressions;
using ExamSession.Domain.Common;

namespace ExamSession.Domain.ValueObjects;

// Create value object for CourseCode representing the unique identifier of a university course
// Validation rules:
// - Format: 2-4 uppercase letters optionally followed by a digit
// - Must not be empty or whitespace
// Valid examples: "PSSC", "BD", "MATH1"
// Invalid examples: "pssc" (lowercase), "P" (too short), "ABCDE" (too long), ""
// Follow the pattern from copilot-instructions.md
public sealed partial record CourseCode
{
    // \z, not $: $ would also accept a trailing newline ("PSSC\n").
    [GeneratedRegex(@"^[A-Z]{2,4}[0-9]?\z")]
    private static partial Regex Pattern { get; }

    public string Value { get; }

    private CourseCode(string value) => Value = value;

    public static Result<CourseCode, CourseCodeError> Create(string? raw) =>
        raw is not null && Pattern.IsMatch(raw) ? new CourseCode(raw) : new CourseCodeError(raw);

    public override string ToString() => Value;
}
