using HerdrTest.Api.Errors;
using HerdrTest.Api.Models;
using HerdrTest.Api.Services;

namespace HerdrTest.Tests;

public class BookingServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    private readonly RoomService _rooms = new();
    private readonly BookingService _service;
    private readonly Room _room;

    public BookingServiceTests()
    {
        _service = new BookingService(_rooms, new FixedTimeProvider(Now));
        _room = _rooms.Create("Sala Azul", capacity: 10);
    }

    [Fact]
    public void Create_StoresActiveBookingInUtc()
    {
        var startsAt = new DateTimeOffset(2026, 12, 5, 9, 0, 0, TimeSpan.FromHours(-3));

        var booking = _service.Create(_room.Id, "  Daily  ", 5, startsAt, startsAt.AddHours(1));

        Assert.Equal(BookingStatus.Active, booking.Status);
        Assert.Equal("Daily", booking.Title);
        Assert.Equal(TimeSpan.Zero, booking.StartsAt.Offset);
        Assert.Equal(startsAt, booking.StartsAt);
        Assert.Same(booking, _service.GetById(booking.Id));
    }

    [Fact]
    public void Create_UnknownRoom_ThrowsNotFound()
    {
        Assert.Throws<NotFoundException>(() => _service.Create(Guid.NewGuid(), "x", 1, At(10), At(11)));
    }

    [Fact]
    public void Create_MoreAttendeesThanCapacity_ThrowsBusinessRule()
    {
        Assert.Throws<BusinessRuleException>(() => _service.Create(_room.Id, "x", 11, At(10), At(11)));
    }

    [Fact]
    public void Create_StartingNowOrInThePast_ThrowsBusinessRule()
    {
        Assert.Throws<BusinessRuleException>(() => _service.Create(_room.Id, "x", 1, Now, Now.AddHours(1)));
        Assert.Throws<BusinessRuleException>(() => _service.Create(_room.Id, "x", 1, Now.AddHours(-1), Now.AddHours(1)));
    }

    [Theory]
    [InlineData(10, 11)] // same slot
    [InlineData(9, 11)] // contains the existing booking
    [InlineData(10.5, 10.75)] // inside it
    [InlineData(9.5, 10.5)] // overlaps the start
    [InlineData(11.5, 12.5)] // overlaps the end (existing booking is 10:00-12:00)
    public void Create_OverlappingActiveBooking_ThrowsConflict(double startHour, double endHour)
    {
        _service.Create(_room.Id, "existing", 1, At(10), At(12));

        Assert.Throws<ConflictException>(() => _service.Create(_room.Id, "new", 1, At(startHour), At(endHour)));
    }

    [Fact]
    public void Create_AdjacentBookings_DoNotOverlap()
    {
        _service.Create(_room.Id, "first", 1, At(10), At(11));

        var second = _service.Create(_room.Id, "second", 1, At(11), At(12));

        Assert.Equal(BookingStatus.Active, second.Status);
    }

    [Fact]
    public void Create_SameSlotInAnotherRoom_IsAllowed()
    {
        var otherRoom = _rooms.Create("Sala Verde", 10);
        _service.Create(_room.Id, "a", 1, At(10), At(11));

        var booking = _service.Create(otherRoom.Id, "b", 1, At(10), At(11));

        Assert.Equal(otherRoom.Id, booking.RoomId);
    }

    [Fact]
    public void Cancel_FreesTheSlot_AndIsIdempotent()
    {
        var booking = _service.Create(_room.Id, "a", 1, At(10), At(11));

        Assert.Equal(BookingStatus.Cancelled, _service.Cancel(booking.Id).Status);
        Assert.Equal(BookingStatus.Cancelled, _service.Cancel(booking.Id).Status);

        var rebooked = _service.Create(_room.Id, "b", 1, At(10), At(11));
        Assert.Equal(BookingStatus.Active, rebooked.Status);
    }

    [Fact]
    public void Cancel_UnknownBooking_ThrowsNotFound()
    {
        Assert.Throws<NotFoundException>(() => _service.Cancel(Guid.NewGuid()));
    }

    [Fact]
    public void GetAll_FiltersByRoom_OrderedByStart()
    {
        var otherRoom = _rooms.Create("Sala Verde", 10);
        var late = _service.Create(_room.Id, "late", 1, At(14), At(15));
        var early = _service.Create(_room.Id, "early", 1, At(9), At(10));
        _service.Create(otherRoom.Id, "other", 1, At(9), At(10));

        Assert.Equal([early.Id, late.Id], _service.GetAll(_room.Id).Select(b => b.Id));
        Assert.Equal(3, _service.GetAll(roomId: null).Count);
        Assert.Empty(_service.GetAll(Guid.NewGuid()));
    }

    [Fact]
    public async Task Create_ConcurrentRequestsForSameSlot_OnlyOneSucceeds()
    {
        const int attempts = 50;

        var results = await Task.WhenAll(Enumerable.Range(0, attempts).Select(i => Task.Run(() =>
        {
            try
            {
                _service.Create(_room.Id, $"attempt {i}", 1, At(10), At(11));
                return true;
            }
            catch (ConflictException)
            {
                return false;
            }
        })));

        Assert.Single(results, succeeded => succeeded);
    }

    /// <summary>Tomorrow (relative to <see cref="Now"/>) at the given UTC hour.</summary>
    private static DateTimeOffset At(double hour) => Now.Date.AddDays(1).AddHours(hour);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
