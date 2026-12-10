using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ProjectTaskManagement.Api.DTOs.Users;
using ProjectTaskManagement.Core.Entities;

namespace ProjectTaskManagement.Api.Security;

public class JwtTokenIssuer(IConfiguration configuration, TimeProvider timeProvider)
{
    private const int LifetimeSeconds = 15 * 60;
    private readonly JsonWebTokenHandler _handler = new();
    private readonly Lazy<SigningCredentials> _signingCredentials = new(() => CreateSigningCredentials(configuration));

    public LoginResponse Issue(User user)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = configuration["Jwt:Issuer"] ?? "ProjectTaskManagement",
            Audience = configuration["Jwt:Audience"] ?? "ProjectTaskManagement.Api",
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddSeconds(LifetimeSeconds),
            Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = user.Id.ToString() },
            SigningCredentials = _signingCredentials.Value
        });

        return new LoginResponse
        {
            AccessToken = token,
            TokenType = "Bearer",
            ExpiresIn = LifetimeSeconds
        };
    }

    private static SigningCredentials CreateSigningCredentials(IConfiguration configuration)
    {
        var encodedKey = configuration["Jwt:SigningKey"];
        Span<byte> key = stackalloc byte[32];
        if (encodedKey is null || !Convert.TryFromBase64String(encodedKey, key, out var length) || length != key.Length)
        {
            throw new InvalidOperationException("Configure Jwt:SigningKey with 32 random bytes encoded as Base64.");
        }

        return new SigningCredentials(new SymmetricSecurityKey(key.ToArray()), SecurityAlgorithms.HmacSha256);
    }
}
