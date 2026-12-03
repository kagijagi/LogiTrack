using LogiTrack.API.Caching;
using LogiTrack.API.Contracts;
using LogiTrack.Core.Abstractions;
using LogiTrack.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace LogiTrack.API.Controllers;

[ApiController]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[Route("api/inventory")]
public class InventoryController(
    IInventoryService inventory, 
    IMemoryCache cache, 
    ReadCacheKeys keys) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<InventoryItemResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<InventoryItemResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var key = keys.Inventory;
        if (cache.TryGetValue(key, out List<InventoryItemResponse>? cached) && cached is not null)
            return cached;

        var items = await inventory.GetAllAsync(cancellationToken);
        return cache.Set(key, items.ConvertAll(InventoryItemResponse.FromModel), ReadCacheKeys.Lifetime);
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.ManagerOrAdmin)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<InventoryItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<InventoryItemResponse>> Create(CreateInventoryItemRequest request, CancellationToken cancellationToken)
    {
        var item = new InventoryItem { Name = request.Name, Quantity = request.Quantity, Location = request.Location };
        item.ItemId = await inventory.CreateAsync(item, cancellationToken);
        keys.InvalidateInventory();
        return StatusCode(StatusCodes.Status201Created, InventoryItemResponse.FromModel(item));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = UserRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await inventory.DeleteAsync(id, cancellationToken);
        if (!deleted)
            return NotFound();

        keys.InvalidateInventory();
        keys.InvalidateOrderDetails();
        return NoContent();
    }
}
