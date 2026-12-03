using LogiTrack.API.Contracts;
using LogiTrack.Core.Abstractions;
using LogiTrack.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LogiTrack.API.Controllers;

[ApiController]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[Route("api/inventory")]
public class InventoryController(IInventoryService inventory) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<InventoryItemResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<InventoryItemResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await inventory.GetAllAsync(cancellationToken);
        return items.ConvertAll(InventoryItemResponse.FromModel);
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
        return deleted ? NoContent() : NotFound();
    }
}
