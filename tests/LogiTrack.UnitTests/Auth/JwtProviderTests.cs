using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using LogiTrack.Core.Models;
using LogiTrack.Infrastructure.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LogiTrack.UnitTests.Auth;

public class JwtProviderTests
{
    [Fact]
    public void GeneratedTokenValidatesWithConfiguredSettingsAndCarriesBothAssignedRoles()
    {
        var settings = new JwtOptions
        {
            Issuer = "UnitTests", Audience = "UnitTests.API", ExpiryInMinutes = 15,
            SecretKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
        };
        var id = Guid.NewGuid();
        var provider = new JwtProvider(Options.Create(settings));
        var token = provider.Generate(id, [UserRoles.Manager, UserRoles.Admin]);
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(token, new TokenValidationParameters
        {
            ValidIssuer = settings.Issuer, ValidAudience = settings.Audience,
            IssuerSigningKey = settings.GetSigningKey(), ValidateIssuerSigningKey = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256], RoleClaimType = "role"
        }, out var validated);

        Assert.Equal(id.ToString(), principal.FindFirst("userId")?.Value);
        Assert.True(principal.IsInRole(UserRoles.Manager));
        Assert.True(principal.IsInRole(UserRoles.Admin));
        Assert.Equal(TimeSpan.FromMinutes(15), validated.ValidTo - validated.ValidFrom);
    }
}
