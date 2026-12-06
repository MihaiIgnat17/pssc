using System.Text.RegularExpressions;
using ExamSession.Domain.Common;

namespace ExamSession.Domain.ValueObjects;

// Create value object for RoomNumber representing an exam room in a faculty building
// Validation rules:
// - Format: one uppercase letter (building) followed by exactly 3 digits (floor and room)
// - Must not be empty or whitespace
// Valid examples: "A101", "B012"
// Invalid examples: "a101" (lowercase), "A1" (too short), "101" (no building), ""
// Follow the pattern from copilot-instructions.md
public sealed partial record RoomNumber
{
    [GeneratedRegex(@"^[A-Z][0-9]{3}\z")]
    private static partial Regex Pattern { get; }

    public string Value { get; }

    private RoomNumber(string value) => Value = value;

    public static Result<RoomNumber, RoomNumberError> Create(string? raw) =>
        raw is not null && Pattern.IsMatch(raw) ? new RoomNumber(raw) : new RoomNumberError(raw);

    public override string ToString() => Value;
}
