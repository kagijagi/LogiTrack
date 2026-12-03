using System.ComponentModel.DataAnnotations;

namespace LogiTrack.API.Contracts;

public class CreateOrderRequest : IValidatableObject
{
    [Required]
    public required string CustomerName { get; init; }

    public required DateTime DatePlaced { get; init; }

    [Required]
    public required List<int> ItemIds { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ItemIds.Any(id => id <= 0) || 
            ItemIds.Distinct().Count() != ItemIds.Count)
            yield return new ValidationResult("Item IDs must be positive and unique.", [nameof(ItemIds)]);
    }
}
