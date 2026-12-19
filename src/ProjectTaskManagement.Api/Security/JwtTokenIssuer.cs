using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ProjectTaskManagement.Api.DTOs.Users;
using ProjectTaskManagement.Core.Entities;

namespace ProjectTaskManagement.Api.Security;

public class JwtTokenIssuer(JwtSettings settings, TimeProvider timeProvider)
{
    private const int LifetimeSeconds = 15 * 60;
    private readonly JsonWebTokenHandler _handler = new();
    private readonly Lazy<SigningCredentials> _signingCredentials =
        new(() => new SigningCredentials(settings.SigningKey, JwtSettings.Algorithm));

    public LoginResponse Issue(User user)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddSeconds(LifetimeSeconds),
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
                [JwtSettings.RoleClaimType] = user.Role.ToString()
            },
            SigningCredentials = _signingCredentials.Value
        });

        return new LoginResponse
        {
            AccessToken = token,
            TokenType = "Bearer",
            ExpiresIn = LifetimeSeconds
        };
    }
}
