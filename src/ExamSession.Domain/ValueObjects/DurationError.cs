using System.Diagnostics;

namespace ExamSession.Domain.ValueObjects;

public abstract record DurationError
{
    private DurationError() { }

    public sealed record NotANumber(string? Raw) : DurationError;
    public sealed record OutOfRange(int Minutes) : DurationError;

    public string ToMessage() => this switch
    {
        NotANumber e => $"Durata '{e.Raw}' nu este un număr întreg de minute.",
        OutOfRange e => $"Durata de {e.Minutes} minute nu este permisă: între {Duration.Minimum} și {Duration.Maximum}.",
        _ => throw new UnreachableException(),
    };
}
