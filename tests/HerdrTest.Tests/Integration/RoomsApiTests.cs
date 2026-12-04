using System.Net;
using System.Net.Http.Json;
using HerdrTest.Api.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HerdrTest.Tests.Integration;

public sealed class RoomsApiTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public RoomsApiTests()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task Create_Returns201WithLocation()
    {
        var response = await _client.PostAsJsonAsync("/api/rooms", new { name = "Sala Azul", capacity = 8 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.EndsWith("/api/rooms/" + await ReadId(response), response.Headers.Location.ToString());
        await AssertProblemMediaTypeWhenError(response);
    }

    [Fact]
    public async Task GetAll_Returns200WithCreatedRooms()
    {
        await _client.PostAsJsonAsync("/api/rooms", new { name = "Sala Bravo", capacity = 4 });
        await _client.PostAsJsonAsync("/api/rooms", new { name = "Sala Alpha", capacity = 2 });

        var response = await _client.GetAsync("/api/rooms");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rooms = await response.Content.ReadFromJsonAsync<RoomResponse[]>();
        Assert.NotNull(rooms);
        Assert.Equal(["Sala Alpha", "Sala Bravo"], rooms.Select(room => room.Name));
    }

    [Fact]
    public async Task GetById_UnknownRoom_Returns404ProblemDetails()
    {
        var response = await _client.GetAsync($"/api/rooms/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertProblemDetails(response);
    }

    [Theory]
    [InlineData("", 4)]
    [InlineData("Sala Valida", 0)]
    public async Task Create_InvalidRequest_Returns400ProblemDetails(string name, int capacity)
    {
        var response = await _client.PostAsJsonAsync("/api/rooms", new { name, capacity });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertProblemDetails(response);
    }

    [Fact]
    public async Task Create_DuplicateName_Returns409ProblemDetails()
    {
        await _client.PostAsJsonAsync("/api/rooms", new { name = "Sala Reuniao", capacity = 6 });

        var response = await _client.PostAsJsonAsync("/api/rooms", new { name = "  sala reuniao  ", capacity = 10 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await AssertProblemDetails(response);
    }

    private static async Task<string> ReadId(HttpResponseMessage response)
    {
        var room = await response.Content.ReadFromJsonAsync<RoomResponse>();
        Assert.NotNull(room);
        return room.Id.ToString();
    }

    private static async Task AssertProblemDetails(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"status\"", content);
    }

    private static async Task AssertProblemMediaTypeWhenError(HttpResponseMessage response)
    {
        if ((int)response.StatusCode >= 400)
        {
            await AssertProblemDetails(response);
        }
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
