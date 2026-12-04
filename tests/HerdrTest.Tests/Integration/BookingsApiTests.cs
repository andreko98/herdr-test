using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HerdrTest.Api.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HerdrTest.Tests.Integration;

public sealed class BookingsApiTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public BookingsApiTests()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(new FixedTimeProvider(Now));
            });
        });
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task Create_Returns201WithActiveStatusAndLocation()
    {
        var roomId = await CreateRoom("Sala Criacao", 10);
        var startsAt = Now.AddHours(2);

        var response = await _client.PostAsJsonAsync("/api/bookings", new
        {
            roomId,
            title = "Planning",
            attendees = 5,
            startsAt,
            endsAt = startsAt.AddHours(1)
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Active", document.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Create_EndBeforeStart_Returns400ProblemDetails()
    {
        var roomId = await CreateRoom("Sala Inicio", 10);
        var startsAt = Now.AddHours(2);

        var response = await _client.PostAsJsonAsync("/api/bookings", new
        {
            roomId,
            title = "Invalid",
            attendees = 2,
            startsAt,
            endsAt = startsAt.AddMinutes(-1)
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertProblemDetails(response);
    }

    [Fact]
    public async Task Create_DurationOver8Hours_Returns400ProblemDetails()
    {
        var roomId = await CreateRoom("Sala Duracao", 10);
        var startsAt = Now.AddHours(2);

        var response = await _client.PostAsJsonAsync("/api/bookings", new
        {
            roomId,
            title = "Long meeting",
            attendees = 2,
            startsAt,
            endsAt = startsAt.AddHours(8).AddMinutes(1)
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertProblemDetails(response);
    }

    [Fact]
    public async Task Create_MissingFields_Returns400ProblemDetails()
    {
        var response = await _client.PostAsJsonAsync("/api/bookings", new
        {
            title = "Missing dates",
            attendees = 2
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertProblemDetails(response);
    }

    [Fact]
    public async Task Create_UnknownRoom_Returns404ProblemDetails()
    {
        var startsAt = Now.AddHours(2);

        var response = await _client.PostAsJsonAsync("/api/bookings", new
        {
            roomId = Guid.NewGuid(),
            title = "Unknown",
            attendees = 1,
            startsAt,
            endsAt = startsAt.AddHours(1)
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertProblemDetails(response);
    }

    [Fact]
    public async Task Create_OverlappingBooking_Returns409ProblemDetails()
    {
        var roomId = await CreateRoom("Sala Sobreposta", 10);
        var startsAt = Now.AddHours(2);
        var request = new
        {
            roomId,
            title = "First",
            attendees = 2,
            startsAt,
            endsAt = startsAt.AddHours(2)
        };
        Assert.Equal(HttpStatusCode.Created, (await _client.PostAsJsonAsync("/api/bookings", request)).StatusCode);

        var response = await _client.PostAsJsonAsync("/api/bookings", new
        {
            roomId,
            title = "Overlap",
            attendees = 2,
            startsAt = startsAt.AddHours(1),
            endsAt = startsAt.AddHours(3)
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await AssertProblemDetails(response);
    }

    [Fact]
    public async Task Create_MoreAttendeesThanCapacity_Returns422ProblemDetails()
    {
        var roomId = await CreateRoom("Sala Pequena", 4);
        var startsAt = Now.AddHours(2);

        var response = await _client.PostAsJsonAsync("/api/bookings", new
        {
            roomId,
            title = "Many people",
            attendees = 5,
            startsAt,
            endsAt = startsAt.AddHours(1)
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        await AssertProblemDetails(response);
    }

    [Fact]
    public async Task Create_StartInPast_Returns422ProblemDetails()
    {
        var roomId = await CreateRoom("Sala Passado", 10);

        var response = await _client.PostAsJsonAsync("/api/bookings", new
        {
            roomId,
            title = "Past",
            attendees = 2,
            startsAt = Now.AddHours(-1),
            endsAt = Now.AddHours(1)
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        await AssertProblemDetails(response);
    }

    [Fact]
    public async Task Delete_CancelsBookingThenIsIdempotentAndUnknownReturns404()
    {
        var roomId = await CreateRoom("Sala Cancelamento", 10);
        var startsAt = Now.AddHours(2);
        var createResponse = await _client.PostAsJsonAsync("/api/bookings", new
        {
            roomId,
            title = "Cancel me",
            attendees = 2,
            startsAt,
            endsAt = startsAt.AddHours(1)
        });

        using var createdDocument = JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
        var id = createdDocument.RootElement.GetProperty("id").GetGuid();

        var firstDelete = await _client.DeleteAsync($"/api/bookings/{id}");
        var secondDelete = await _client.DeleteAsync($"/api/bookings/{id}");
        var unknownDelete = await _client.DeleteAsync($"/api/bookings/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NoContent, firstDelete.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, secondDelete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownDelete.StatusCode);
        await AssertProblemDetails(unknownDelete);

        var getResponse = await _client.GetAsync($"/api/bookings/{id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        using var getDocument = JsonDocument.Parse(await getResponse.Content.ReadAsStringAsync());
        Assert.Equal("Cancelled", getDocument.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task GetAll_FiltersByRoomAndUnknownRoomReturnsEmptyList()
    {
        var firstRoomId = await CreateRoom("Sala Filtro A", 10);
        var secondRoomId = await CreateRoom("Sala Filtro B", 10);
        var firstStart = Now.AddHours(2);
        var secondStart = Now.AddHours(4);

        await _client.PostAsJsonAsync("/api/bookings", new
        {
            roomId = firstRoomId,
            title = "First room",
            attendees = 2,
            startsAt = firstStart,
            endsAt = firstStart.AddHours(1)
        });
        await _client.PostAsJsonAsync("/api/bookings", new
        {
            roomId = secondRoomId,
            title = "Second room",
            attendees = 2,
            startsAt = secondStart,
            endsAt = secondStart.AddHours(1)
        });

        var filteredResponse = await _client.GetAsync($"/api/bookings?roomId={firstRoomId}");
        Assert.Equal(HttpStatusCode.OK, filteredResponse.StatusCode);
        using var filteredDocument = JsonDocument.Parse(await filteredResponse.Content.ReadAsStringAsync());
        Assert.Equal(1, filteredDocument.RootElement.GetArrayLength());
        Assert.Equal(firstRoomId, filteredDocument.RootElement[0].GetProperty("roomId").GetGuid());

        var unknownResponse = await _client.GetAsync($"/api/bookings?roomId={Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.OK, unknownResponse.StatusCode);
        using var unknownDocument = JsonDocument.Parse(await unknownResponse.Content.ReadAsStringAsync());
        Assert.Equal(0, unknownDocument.RootElement.GetArrayLength());
    }

    private async Task<Guid> CreateRoom(string name, int capacity)
    {
        var response = await _client.PostAsJsonAsync("/api/rooms", new { name, capacity });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var room = await response.Content.ReadFromJsonAsync<RoomResponse>();
        Assert.NotNull(room);
        return room.Id;
    }

    private static async Task AssertProblemDetails(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"status\"", content);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
