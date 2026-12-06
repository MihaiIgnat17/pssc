using System.Diagnostics;
using ExamSession.Domain.ValueObjects;

namespace ExamSession.Domain.Errors;

/// <summary>Why no room could be allocated. Each case has a different fix, so they are kept apart.</summary>
public abstract record AllocateRoomError
{
    private AllocateRoomError() { }

    /// <summary>ConflictCapacitateDetectat: the administrator has to adjust the capacity.</summary>
    public sealed record NoHallLargeEnough(Capacity Needed) : AllocateRoomError;

    /// <summary>ConflictOrarDetectat: the professor has to propose other dates.</summary>
    public sealed record NoHallFree(IReadOnlyList<ExamDate> ProposedDates) : AllocateRoomError;

    public string ToMessage() => this switch
    {
        NoHallLargeEnough e => $"Nicio sală nu are cel puțin {e.Needed} locuri.",
        NoHallFree e => $"Sălile încăpătoare sunt ocupate la toate datele propuse: {string.Join(", ", e.ProposedDates)}.",
        _ => throw new UnreachableException(),
    };
}
