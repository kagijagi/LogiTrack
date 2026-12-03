using System.ComponentModel.DataAnnotations;

namespace LogiTrack.API.Contracts;

public sealed class RegisterRequest
{
    [Required, StringLength(200)]
    public required string Name { get; init; }

    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }
}
