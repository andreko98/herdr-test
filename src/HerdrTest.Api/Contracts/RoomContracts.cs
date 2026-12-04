using System.ComponentModel.DataAnnotations;

namespace HerdrTest.Api.Contracts;

public sealed record CreateRoomRequest(
    [Required, StringLength(RoomLimits.MaxNameLength, MinimumLength = 1)] string Name,
    [Range(RoomLimits.MinCapacity, RoomLimits.MaxCapacity)] int Capacity);

public sealed record RoomResponse(Guid Id, string Name, int Capacity);

public static class RoomLimits
{
    public const int MaxNameLength = 100;
    public const int MinCapacity = 1;
    public const int MaxCapacity = 500;
}
