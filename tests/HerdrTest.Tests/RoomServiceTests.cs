using System.Collections.Concurrent;
using HerdrTest.Api.Errors;
using HerdrTest.Api.Services;

namespace HerdrTest.Tests;

public class RoomServiceTests
{
    [Fact]
    public void Create_ThenGetById_ReturnsRoom()
    {
        var service = new RoomService();

        var created = service.Create("Sala A", 4);
        var found = service.GetById(created.Id);

        Assert.NotNull(found);
        Assert.Equal(created.Id, found.Id);
        Assert.Equal("Sala A", found.Name);
        Assert.Equal(4, found.Capacity);
    }

    [Fact]
    public void GetById_UnknownId_ReturnsNull()
    {
        var service = new RoomService();

        Assert.Null(service.GetById(Guid.NewGuid()));
    }

    [Fact]
    public void GetAll_ReturnsRoomsOrderedByName()
    {
        var service = new RoomService();
        service.Create("Charlie", 2);
        service.Create("Alpha", 2);
        service.Create("Bravo", 2);

        var names = service.GetAll().Select(room => room.Name).ToList();

        Assert.Equal(new[] { "Alpha", "Bravo", "Charlie" }, names);
    }

    [Fact]
    public void Create_DuplicateName_WithDifferentCaseOrSpaces_ThrowsConflict()
    {
        var service = new RoomService();
        service.Create("Sala A", 4);

        Assert.Throws<ConflictException>(() => service.Create("  sala a  ", 4));
    }

    [Fact]
    public void Create_TrimsNameBeforeStoring()
    {
        var service = new RoomService();

        var created = service.Create("  Sala Nova  ", 4);

        Assert.Equal("Sala Nova", created.Name);
        Assert.Equal("Sala Nova", service.GetById(created.Id)!.Name);
    }

    [Fact]
    public void Create_ConcurrentSameName_ExactlyOneSucceeds()
    {
        var service = new RoomService();
        const int attempts = 16;
        var outcomes = new ConcurrentBag<Exception?>();

        Parallel.For(0, attempts, _ =>
        {
            try
            {
                service.Create("Sala X", 4);
                outcomes.Add(null);
            }
            catch (Exception ex)
            {
                outcomes.Add(ex);
            }
        });

        Assert.Equal(1, outcomes.Count(outcome => outcome is null));
        Assert.Equal(attempts - 1, outcomes.Count(outcome => outcome is ConflictException));
        Assert.Single(service.GetAll());
    }
}
