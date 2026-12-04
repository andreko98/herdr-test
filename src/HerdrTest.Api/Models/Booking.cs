namespace HerdrTest.Api.Models;

public sealed record Booking(
    Guid Id,
    Guid RoomId,
    string Title,
    int Attendees,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    BookingStatus Status)
{
    /// <summary>Half-open intervals: a booking ending at 10:00 does not overlap one starting at 10:00.</summary>
    public bool Overlaps(DateTimeOffset startsAt, DateTimeOffset endsAt) => StartsAt < endsAt && startsAt < EndsAt;
}
