using ExamSession.Domain.ValueObjects;

namespace ExamSession.Domain.States;

/// <summary>A room that can host exams, with the intervals in which it is already taken.</summary>
public sealed record ExamHall(RoomNumber Number, Capacity Capacity, IReadOnlyList<HallBooking> Bookings)
{
    public bool IsFree(ExamDate start, Duration duration) =>
        !Bookings.Any(booking => booking.Overlaps(new HallBooking(start, duration)));
}

public sealed record HallBooking(ExamDate Start, Duration Duration)
{
    private DateTime End => Start.Start.AddMinutes(Duration.Minutes);

    // Strict comparison: an exam may start exactly when the previous one ends.
    public bool Overlaps(HallBooking other) => Start.Start < other.End && other.Start.Start < End;
}
