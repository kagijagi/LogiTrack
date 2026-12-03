using LogiTrack.Core.Models;

namespace LogiTrack.UnitTests.Models;

public class DomainTests
{
    [Fact]
    public void NegativeQuantityIsRejectedAndPreviousQuantityIsPreserved()
    {
        var item = new InventoryItem { Quantity = 12 };
        Assert.Throws<ArgumentOutOfRangeException>(() => item.Quantity = -1);
        Assert.Equal(12, item.Quantity);
        item.Quantity = 0;
        Assert.Equal(0, item.Quantity);
    }

    [Fact]
    public void OrderSummaryCountsPositionsAndRemovalReportsWhetherItemWasPresent()
    {
        var order = new Order { OrderId = 42, CustomerName = "Samir", DatePlaced = new DateTime(2025, 4, 5) };
        Assert.Equal(1, order.AddItem(new InventoryItem { ItemId = 2, Quantity = 12 }));
        Assert.Equal(2, order.AddItem(new InventoryItem { ItemId = 3 }));
        Assert.Equal("Order #42 for Samir | Items: 2 | Placed: 4/5/2025", order.GetOrderSummary());
        Assert.True(order.RemoveItem(2));
        Assert.False(order.RemoveItem(2));
        Assert.Equal(3, Assert.Single(order.Items).ItemId);
    }
}
