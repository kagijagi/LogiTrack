using System.ComponentModel.DataAnnotations;
using LogiTrack.API.Contracts;

namespace LogiTrack.UnitTests.Contracts;

public class RequestValidationTests
{
    [Theory]
    [InlineData(2, 3, true)]
    [InlineData(2, 2, false)]
    [InlineData(0, 3, false)]
    [InlineData(2, -1, false)]
    public void OrderRequiresPositiveDistinctItemIds(int first, int second, bool expected)
    {
        var request = new CreateOrderRequest { CustomerName = "Samir", DatePlaced = DateTime.Today, ItemIds = [first, second] };
        Assert.Equal(expected, Validator.TryValidateObject(request, new(request), null, true));
    }

    [Theory]
    [InlineData("Cart", 0, "B", true)]
    [InlineData(" ", 1, "B", false)]
    [InlineData("Cart", -1, "B", false)]
    [InlineData("Cart", 1, "", false)]
    public void InventoryRequiresNameLocationAndNonNegativeQuantity(string name, int quantity, string location, bool expected)
    {
        var request = new CreateInventoryItemRequest { Name = name, Quantity = quantity, Location = location };
        Assert.Equal(expected, Validator.TryValidateObject(request, new(request), null, true));
    }
}
