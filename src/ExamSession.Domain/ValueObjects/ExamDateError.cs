using System.Diagnostics;
using System.Globalization;

namespace ExamSession.Domain.ValueObjects;

public abstract record ExamDateError
{
    private ExamDateError() { }

    public sealed record InvalidFormat(string? Raw) : ExamDateError;
    public sealed record OutsideWorkingHours(TimeOnly Time) : ExamDateError;

    public string ToMessage() => this switch
    {
        InvalidFormat e => $"Data '{e.Raw}' nu este validă: se așteaptă o dată existentă, în formatul {ExamDate.Format}.",
        OutsideWorkingHours e => string.Create(CultureInfo.InvariantCulture,
            $"Ora {e.Time:HH:mm} nu este permisă: examenul începe între {ExamDate.EarliestStart:HH:mm} și {ExamDate.LatestStart:HH:mm}."),
        _ => throw new UnreachableException(),
    };
}
