using ExamSession.Domain.Common;
using ExamSession.Domain.States;
using ExamSession.Domain.ValueObjects;

namespace ExamSession.App;

/// <summary>Builds domain objects from hard-coded samples, where an error would be a bug in the sample itself.</summary>
internal static class SampleData
{
    public static T Sample<T, TError>(Result<T, TError> result) =>
        result.Match(value => value, error => throw new InvalidOperationException($"Exemplu invalid: {error}"));

    public static ExamHall Hall(string number, int seats, params (string Start, int Minutes)[] bookings) =>
        new(Sample(RoomNumber.Create(number)), Sample(Capacity.Create(seats)),
            [.. bookings.Select(b => new HallBooking(Sample(ExamDate.Parse(b.Start)), Sample(Duration.Create(b.Minutes))))]);
}
