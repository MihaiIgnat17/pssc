using System.Diagnostics;

namespace ExamSession.Domain.Errors;

// Create ScheduleExamError, following the pattern from copilot-instructions.md
//
// Error (closed hierarchy, one case per workflow step that can fail):
// - Validation: the proposal is not valid (all validation errors)
// - RoomAllocation: the proposal is valid, but no room fits

/// <summary>Why an exam could not be scheduled.</summary>
public abstract record ScheduleExamError
{
    private ScheduleExamError() { }

    public sealed record Validation(IReadOnlyList<ValidationError> Errors) : ScheduleExamError;
    public sealed record RoomAllocation(AllocateRoomError Error) : ScheduleExamError;

    public IReadOnlyList<string> ToMessages() => this switch
    {
        Validation e => [.. e.Errors.Select(error => error.ToMessage())],
        RoomAllocation e => [e.Error.ToMessage()],
        _ => throw new UnreachableException(),
    };
}
