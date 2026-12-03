using LogiTrack.API.Caching;
using LogiTrack.API.Contracts;
using LogiTrack.Core.Abstractions;
using LogiTrack.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace LogiTrack.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoles.ManagerOrAdmin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[Route("api/orders")]
public class OrderController(
    IOrdersService orders, 
    IMemoryCache cache, 
    ReadCacheKeys keys) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<OrderSummary>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<OrderSummary>>> GetAll(CancellationToken cancellationToken)
    {
        var key = keys.OrderSummaries;
        if (cache.TryGetValue(key, out List<OrderSummary>? cached) && cached is not null)
            return cached;

        var summaries = await orders.GetSummariesAsync(cancellationToken);
        return cache.Set(key, summaries, ReadCacheKeys.Lifetime);
    }

    [HttpPost]
    [ProducesResponseType<OrderSummary>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderSummary>> Create(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var order = new Order
        {
            CustomerName = request.CustomerName,
            DatePlaced = request.DatePlaced,
            Items = request.ItemIds.ConvertAll(id => new InventoryItem { ItemId = id })
        };

        try
        {
            var id = await orders.CreateAsync(order, cancellationToken);
            keys.InvalidateOrderSummaries();
            return CreatedAtAction(nameof(GetById), new { id }, new OrderSummary(id, order.CustomerName, order.DatePlaced));
        }
        catch (KeyNotFoundException ex)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: ex.Message);
        }
        catch (InventoryItemAssignmentException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, detail: ex.Message);
        }
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<OrderDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var key = keys.OrderDetails(id);
        if (cache.TryGetValue(key, out OrderDetailResponse? cached) && cached is not null)
            return cached;

        var order = await orders.GetByIdAsync(id, cancellationToken);
        if (order is null)
            return NotFound();

        var detail = new OrderDetailResponse(order.OrderId, order.CustomerName, order.DatePlaced,
            order.Items.ConvertAll(InventoryItemResponse.FromModel));
        return cache.Set(key, detail, ReadCacheKeys.OrderDetailsLifetime);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await orders.DeleteAsync(id, cancellationToken);
        if (!deleted)
            return NotFound();

        keys.InvalidateOrderSummaries();
        keys.InvalidateOrderDetails();
        return NoContent();
    }
}
