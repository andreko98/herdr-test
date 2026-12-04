using HerdrTest.Api.Contracts;
using HerdrTest.Api.Errors;
using HerdrTest.Api.Models;
using HerdrTest.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HerdrTest.Api.Controllers;

[ApiController]
[Route("api/bookings")]
public sealed class BookingsController(BookingService bookingService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IEnumerable<BookingResponse>>(StatusCodes.Status200OK)]
    public IEnumerable<BookingResponse> GetAll([FromQuery] Guid? roomId) =>
        bookingService.GetAll(roomId).Select(ToResponse);

    [HttpGet("{id:guid}")]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public BookingResponse GetById(Guid id)
    {
        var booking = bookingService.GetById(id) ?? throw new NotFoundException($"Booking '{id}' was not found.");
        return ToResponse(booking);
    }

    [HttpPost]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public ActionResult<BookingResponse> Create(CreateBookingRequest request)
    {
        // [Required] guarantees the nullable fields are present once model validation passes.
        var booking = bookingService.Create(
            request.RoomId!.Value, request.Title, request.Attendees, request.StartsAt!.Value, request.EndsAt!.Value);

        return CreatedAtAction(nameof(GetById), new { id = booking.Id }, ToResponse(booking));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public NoContentResult Cancel(Guid id)
    {
        bookingService.Cancel(id);
        return NoContent();
    }

    private static BookingResponse ToResponse(Booking booking) =>
        new(booking.Id, booking.RoomId, booking.Title, booking.Attendees, booking.StartsAt, booking.EndsAt, booking.Status);
}
