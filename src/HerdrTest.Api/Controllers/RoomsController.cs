using HerdrTest.Api.Contracts;
using HerdrTest.Api.Errors;
using HerdrTest.Api.Models;
using HerdrTest.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HerdrTest.Api.Controllers;

[ApiController]
[Route("api/rooms")]
public sealed class RoomsController : ControllerBase
{
    private readonly RoomService _roomService;

    public RoomsController(RoomService roomService)
    {
        _roomService = roomService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<RoomResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public IEnumerable<RoomResponse> GetAll()
    {
        return _roomService.GetAll().Select(MapToResponse);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RoomResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public RoomResponse GetById(Guid id)
    {
        var room = _roomService.GetById(id)
            ?? throw new NotFoundException($"Room '{id}' was not found.");

        return MapToResponse(room);
    }

    [HttpPost]
    [ProducesResponseType(typeof(RoomResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<RoomResponse> Create(CreateRoomRequest request)
    {
        var room = _roomService.Create(request.Name, request.Capacity);
        var response = MapToResponse(room);

        return CreatedAtAction(nameof(GetById), new { id = room.Id }, response);
    }

    private static RoomResponse MapToResponse(Room room) => new(room.Id, room.Name, room.Capacity);
}
