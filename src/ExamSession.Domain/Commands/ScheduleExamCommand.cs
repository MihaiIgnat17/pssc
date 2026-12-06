namespace ExamSession.Domain.Commands;

/// <summary>A request to schedule an exam, exactly as typed by the user.</summary>
public sealed record ScheduleExamCommand(
    string CourseCode,
    string ProposedDate1,
    string ProposedDate2,
    string ProposedDate3,
    string Duration,
    string ExpectedStudents);
