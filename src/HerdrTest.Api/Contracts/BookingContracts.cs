using System.ComponentModel.DataAnnotations;
using HerdrTest.Api.Models;

namespace HerdrTest.Api.Contracts;

public sealed record CreateBookingRequest(
    [Required] Guid? RoomId,
    [Required, StringLength(BookingLimits.MaxTitleLength, MinimumLength = 1)] string Title,
    [Range(1, RoomLimits.MaxCapacity)] int Attendees,
    [Required] DateTimeOffset? StartsAt,
    [Required] DateTimeOffset? EndsAt) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartsAt is null || EndsAt is null)
        {
            yield break;
        }

        if (EndsAt <= StartsAt)
        {
            yield return new ValidationResult("EndsAt must be after StartsAt.", [nameof(EndsAt)]);
        }
        else if (EndsAt - StartsAt > BookingLimits.MaxDuration)
        {
            yield return new ValidationResult(
                $"A booking cannot last more than {BookingLimits.MaxDuration.TotalHours} hours.",
                [nameof(EndsAt)]);
        }
    }
}

public sealed record BookingResponse(
    Guid Id,
    Guid RoomId,
    string Title,
    int Attendees,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    BookingStatus Status);

public static class BookingLimits
{
    public const int MaxTitleLength = 200;
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(8);
}
