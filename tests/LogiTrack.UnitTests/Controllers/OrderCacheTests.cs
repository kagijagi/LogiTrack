using LogiTrack.API.Caching;
using LogiTrack.API.Controllers;
using LogiTrack.Core.Abstractions;
using LogiTrack.Core.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Internal;
using Moq;

namespace LogiTrack.UnitTests.Controllers;

public class OrderCacheTests
{
    private sealed class Clock : ISystemClock
    {
        public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UnixEpoch;
    }

    [Fact]
    public async Task OrderDetailsReloadAfterFiveMinutesEvenWhenReadDuringTheInterval()
    {
        var clock = new Clock();
        using var cache = new MemoryCache(new MemoryCacheOptions { Clock = clock });
        var orders = new Mock<IOrdersService>(MockBehavior.Strict);
        orders.SetupSequence(service => service.GetByIdAsync(42, CancellationToken.None))
            .ReturnsAsync(new Order { OrderId = 42, CustomerName = "Original" })
            .ReturnsAsync(new Order { OrderId = 42, CustomerName = "Updated" });
        var controller = new OrderController(orders.Object, cache, new ReadCacheKeys());

        Assert.Equal("Original", (await controller.GetById(42, default)).Value!.CustomerName);
        clock.UtcNow = clock.UtcNow.AddMinutes(4);
        Assert.Equal("Original", (await controller.GetById(42, default)).Value!.CustomerName);
        clock.UtcNow = clock.UtcNow.AddMinutes(1);
        Assert.Equal("Updated", (await controller.GetById(42, default)).Value!.CustomerName);
        orders.Verify(service => service.GetByIdAsync(42, CancellationToken.None), Times.Exactly(2));
    }

    [Fact]
    public async Task ReadOverlappingDeletionCannotRepopulateTheCurrentCacheKey()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var pending = new TaskCompletionSource<Order?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var orders = new Mock<IOrdersService>(MockBehavior.Strict);
        orders.SetupSequence(service => service.GetByIdAsync(7, CancellationToken.None))
            .Returns(pending.Task)
            .ReturnsAsync((Order?)null);
        orders.Setup(service => service.DeleteAsync(7, CancellationToken.None)).ReturnsAsync(true);
        var controller = new OrderController(orders.Object, cache, new ReadCacheKeys());

        var earlierRead = controller.GetById(7, default);
        Assert.IsType<NoContentResult>(await controller.Delete(7, default));
        pending.SetResult(new Order { OrderId = 7 });
        Assert.Equal(7, (await earlierRead).Value!.OrderId);
        Assert.IsType<NotFoundResult>((await controller.GetById(7, default)).Result);
    }
}
