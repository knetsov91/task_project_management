using Microsoft.IdentityModel.Tokens;

namespace ProjectTaskManagement.Api.Security;

public class JwtSettings(IConfiguration configuration)
{
    public const string RoleClaimType = "role";
    public const string Algorithm = SecurityAlgorithms.HmacSha256;

    private readonly Lazy<SymmetricSecurityKey> _signingKey =
        new(() => ReadSigningKey(configuration["Jwt:SigningKey"]));

    public string Issuer { get; } = configuration["Jwt:Issuer"] ?? "ProjectTaskManagement";
    public string Audience { get; } = configuration["Jwt:Audience"] ?? "ProjectTaskManagement.Api";
    public SymmetricSecurityKey SigningKey => _signingKey.Value;

    private static SymmetricSecurityKey ReadSigningKey(string? encodedKey)
    {
        Span<byte> key = stackalloc byte[32];
        if (encodedKey is null || !Convert.TryFromBase64String(encodedKey, key, out var length) || length != key.Length)
        {
            throw new InvalidOperationException("Configure Jwt:SigningKey with 32 random bytes encoded as Base64.");
        }

        return new SymmetricSecurityKey(key.ToArray());
    }
}
