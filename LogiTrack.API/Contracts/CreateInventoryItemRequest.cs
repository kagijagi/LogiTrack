using System.ComponentModel.DataAnnotations;

namespace LogiTrack.API.Contracts;

public class CreateInventoryItemRequest
{
    [Required]
    public required string Name { get; init; }

    [Range(0, int.MaxValue)]
    public required int Quantity { get; init; }

    [Required]
    public required string Location { get; init; }
}
