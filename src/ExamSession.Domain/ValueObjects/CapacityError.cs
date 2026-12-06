using System.Diagnostics;

namespace ExamSession.Domain.ValueObjects;

public abstract record CapacityError
{
    private CapacityError() { }

    public sealed record NotANumber(string? Raw) : CapacityError;
    public sealed record TooSmall(int Value) : CapacityError;

    public string ToMessage() => this switch
    {
        NotANumber e => $"Numărul de locuri '{e.Raw}' nu este un număr întreg pozitiv.",
        TooSmall e => $"Numărul de locuri {e.Value} este prea mic: minimum {Capacity.Minimum}.",
        _ => throw new UnreachableException(),
    };
}
