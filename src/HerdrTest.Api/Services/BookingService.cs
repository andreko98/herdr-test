using System.Collections.Concurrent;
using HerdrTest.Api.Errors;
using HerdrTest.Api.Models;

namespace HerdrTest.Api.Services;

public sealed class BookingService(RoomService roomService, TimeProvider timeProvider)
{
    // Bookings are immutable records, so reads need no lock. Writes that depend on the other
    // bookings of a room (overlap check, cancellation) are serialized by a lock per room.
    private readonly ConcurrentDictionary<Guid, Booking> _bookings = new();
    private readonly ConcurrentDictionary<Guid, object> _roomLocks = new();

    public Booking Create(Guid roomId, string title, int attendees, DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        var room = roomService.GetById(roomId)
            ?? throw new NotFoundException($"Room '{roomId}' was not found.");

        if (attendees > room.Capacity)
        {
            throw new BusinessRuleException(
                $"Room '{room.Name}' holds at most {room.Capacity} people; {attendees} were requested.");
        }

        var startsAtUtc = startsAt.ToUniversalTime();
        var endsAtUtc = endsAt.ToUniversalTime();

        lock (GetRoomLock(roomId))
        {
            // Checked inside the lock so a request that waited for it cannot book a slot that already started.
            if (startsAtUtc <= timeProvider.GetUtcNow())
            {
                throw new BusinessRuleException("Bookings must start in the future.");
            }

            var hasOverlap = _bookings.Values.Any(b =>
                b.RoomId == roomId && b.Status == BookingStatus.Active && b.Overlaps(startsAtUtc, endsAtUtc));

            if (hasOverlap)
            {
                throw new ConflictException($"Room '{room.Name}' is already booked for part of that period.");
            }

            var booking = new Booking(
                Guid.NewGuid(), roomId, title.Trim(), attendees, startsAtUtc, endsAtUtc, BookingStatus.Active);
            _bookings[booking.Id] = booking;
            return booking;
        }
    }

    public Booking? GetById(Guid id) => _bookings.GetValueOrDefault(id);

    public IReadOnlyList<Booking> GetAll(Guid? roomId) =>
        _bookings.Values
            .Where(b => roomId is null || b.RoomId == roomId)
            .OrderBy(b => b.StartsAt)
            .ToList();

    /// <summary>Cancels a booking. Cancelling an already cancelled booking is a no-op.</summary>
    public Booking Cancel(Guid id)
    {
        var booking = GetById(id) ?? throw new NotFoundException($"Booking '{id}' was not found.");

        lock (GetRoomLock(booking.RoomId))
        {
            var current = _bookings[id];
            if (current.Status == BookingStatus.Cancelled)
            {
                return current;
            }

            var cancelled = current with { Status = BookingStatus.Cancelled };
            _bookings[id] = cancelled;
            return cancelled;
        }
    }

    private object GetRoomLock(Guid roomId) => _roomLocks.GetOrAdd(roomId, _ => new object());
}
