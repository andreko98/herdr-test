using System.Collections.Concurrent;
using HerdrTest.Api.Errors;
using HerdrTest.Api.Models;

namespace HerdrTest.Api.Services;

public sealed class RoomService
{
    private readonly ConcurrentDictionary<Guid, Room> _rooms = new();
    private readonly ConcurrentDictionary<string, Guid> _idsByName = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _createLock = new();

    public Room Create(string name, int capacity)
    {
        var trimmed = name.Trim();
        var room = new Room(Guid.NewGuid(), trimmed, capacity);

        // Check + insert atomically so concurrent creations with the same name cannot both succeed.
        lock (_createLock)
        {
            if (_idsByName.ContainsKey(trimmed))
            {
                throw new ConflictException($"A room named '{trimmed}' already exists.");
            }

            _rooms[room.Id] = room;
            _idsByName[trimmed] = room.Id;
        }

        return room;
    }

    public Room? GetById(Guid id) => _rooms.TryGetValue(id, out var room) ? room : null;

    public IReadOnlyList<Room> GetAll() =>
        _rooms.Values
            .OrderBy(room => room.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
}
