using System.Text;
using LogiTrack.Core.Abstractions;
using LogiTrack.DataAccess;
using LogiTrack.DataAccess.Identity;
using LogiTrack.Infrastructure.Auth;
using LogiTrack.Infrastructure.Configurations;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LogiTrack.API.Auth;

internal static class IdentityConfiguration
{
    public static void AddLogiTrackIdentity(this WebApplicationBuilder builder)
    {
        // Get the service collection from the builder
        var services = builder.Services;
        services.AddSingleton<IEntityTypeConfiguration<ApplicationUser>, ApplicationUserConfiguration>();
        services.AddSingleton<IEntityTypeConfiguration<IdentityRole<Guid>>, IdentityRoleConfiguration>();

        // Add Identity services with custom ApplicationUser and IdentityRole with Guid as the key type
        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.User.AllowedUserNameCharacters = string.Empty;
        }).AddEntityFrameworkStores<LogiTrackDbContext>();

        // Configure JWT options and validate them
        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.Section)
            .Validate(o => !string.IsNullOrWhiteSpace(o.Issuer) && !string.IsNullOrWhiteSpace(o.Audience),
                "JwtOptions:Issuer and JwtOptions:Audience are required.")
            .Validate(o => o.ExpiryInMinutes > 0 && !string.IsNullOrWhiteSpace(o.SecretKey)
                && Encoding.UTF8.GetByteCount(o.SecretKey) >= 32, "JWT requires a 32-byte key and a positive lifetime.")
            .Validate(o => builder.Environment.IsDevelopment() || !o.SecretKey.StartsWith("DevelopmentOnly-", StringComparison.Ordinal),
                "Override JwtOptions:SecretKey outside Development.")
            .ValidateOnStart();

        // Add a singleton service for JWT provider
        services.AddSingleton<IJwtProvider, JwtProvider>();

        // Configure authentication to use JWT Bearer tokens
        services.AddAuthentication(options =>
        {
            options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
        }).AddJwtBearer();

        // Configure JWT Bearer options with token validation parameters
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, configured) =>
            {
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = configured.Value.GetSigningKey(),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateIssuer = true,
                    ValidIssuer = configured.Value.Issuer,
                    ValidateAudience = true,
                    ValidAudience = configured.Value.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = "userId",
                    RoleClaimType = "role"
                };
            });

        services.AddAuthorization();
    }
}
