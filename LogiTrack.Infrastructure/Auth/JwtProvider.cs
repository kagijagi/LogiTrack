using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LogiTrack.Core.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LogiTrack.Infrastructure.Auth;

public sealed class JwtProvider(IOptions<JwtOptions> options) : IJwtProvider
{
    public string Generate(Guid userId, IEnumerable<string> roles)
    {
        var settings = options.Value;
        var now = DateTime.UtcNow;
        var claims = new List<Claim> { new("userId", userId.ToString()) };
        claims.AddRange(roles.Select(role => new Claim("role", role)));

        var token = new JwtSecurityToken(
            settings.Issuer,
            settings.Audience,
            claims,
            notBefore: now, 
            expires: now.AddMinutes(settings.ExpiryInMinutes),
            signingCredentials: new SigningCredentials(settings.GetSigningKey(), SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
