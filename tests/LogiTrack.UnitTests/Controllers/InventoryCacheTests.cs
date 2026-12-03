using LogiTrack.API.Caching;
using LogiTrack.API.Contracts;
using LogiTrack.API.Controllers;
using LogiTrack.Core.Abstractions;
using LogiTrack.Core.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace LogiTrack.UnitTests.Controllers;

public class InventoryCacheTests
{
    [Fact]
    public async Task CachedEmptyListIsReloadedAfterSuccessfulCreation()
    {
        var item = new InventoryItem { ItemId = 8, Name = "Cart", Quantity = 2, Location = "B" };
        var inventory = new Mock<IInventoryService>(MockBehavior.Strict);
        inventory.SetupSequence(service => service.GetAllAsync(default))
            .ReturnsAsync(new List<InventoryItem>())
            .ReturnsAsync(new List<InventoryItem> { item });
        inventory.Setup(service => service.CreateAsync(It.IsAny<InventoryItem>(), default)).ReturnsAsync(item.ItemId);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var controller = new InventoryController(inventory.Object, cache, new ReadCacheKeys());

        Assert.Empty((await controller.GetAll(default)).Value!);
        Assert.Empty((await controller.GetAll(default)).Value!);
        var request = new CreateInventoryItemRequest { Name = item.Name, Quantity = item.Quantity, Location = item.Location };
        var created = Assert.IsType<ObjectResult>((await controller.Create(request, default)).Result);
        Assert.Equal(201, created.StatusCode);
        Assert.Equal(item.ItemId, Assert.Single((await controller.GetAll(default)).Value!).ItemId);
        inventory.Verify(service => service.GetAllAsync(default), Times.Exactly(2));
    }
}
