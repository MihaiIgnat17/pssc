using System.Globalization;
using ExamSession.Domain.Common;

namespace ExamSession.Domain.ValueObjects;

// Create value object for Capacity representing a number of seats, either needed by an exam or offered by a room
// Validation rules:
// - Whole number, digits only
// - At least 1
// Valid examples: "1", "120"
// Invalid examples: "0" (no seats), "-5", "12.5", "abc", ""
// Follow the pattern from copilot-instructions.md
public sealed record Capacity
{
    public const int Minimum = 1;

    public int Value { get; }

    private Capacity(int value) => Value = value;

    public static Result<Capacity, CapacityError> Create(int value) =>
        value >= Minimum ? new Capacity(value) : new CapacityError.TooSmall(value);

    public static Result<Capacity, CapacityError> Parse(string? raw) =>
        int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out int value)
            ? Create(value)
            : new CapacityError.NotANumber(raw);

    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
