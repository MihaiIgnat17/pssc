namespace ExamSession.Domain.ValueObjects;

public sealed record RoomNumberError(string? Raw)
{
    public string ToMessage() => $"Sala '{Raw}' nu este validă: o literă mare urmată de 3 cifre (ex. A101).";
}
