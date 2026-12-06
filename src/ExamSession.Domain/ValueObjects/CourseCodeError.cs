namespace ExamSession.Domain.ValueObjects;

public sealed record CourseCodeError(string? Raw)
{
    public string ToMessage() => $"Codul de curs '{Raw}' nu este valid: 2-4 litere mari, opțional urmate de o cifră.";
}
