using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace LogiTrack.Infrastructure.Auth;

public sealed class JwtOptions
{
    public const string Section = "JwtOptions";
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string SecretKey { get; init; } = string.Empty;
    public int ExpiryInMinutes { get; init; }

    public SymmetricSecurityKey GetSigningKey() => new(Encoding.UTF8.GetBytes(SecretKey));
}
