using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Moq;
using ProjectTaskManagement.Api.DTOs.Users;
using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Enums;
using ProjectTaskManagement.Core.Interfaces;

namespace ProjectTaskManagement.IntegrationTests;

public class LoginApiTests
{
    private const string Email = "Alice@example.com";
    private const string Password = "test password for login";

    [Theory]
    [InlineData(UserRole.Member, HttpStatusCode.Forbidden)]
    [InlineData(UserRole.Admin, HttpStatusCode.OK)]
    public async Task Login_WithCorrectPassword_ReturnsTokenWithStoredRole(
        UserRole role, HttpStatusCode expectedDirectoryStatus)
    {
        var user = CreateUser();
        user.Role = role;
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, Password);
        using var rootFactory = new WebApplicationFactory<Program>();
        var signingKey = RandomNumberGenerator.GetBytes(32);
        using var factory = CreateFactory(rootFactory, user, signingKey);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = Email, password = Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        Assert.Equal("Bearer", login.TokenType);
        Assert.Equal(900, login.ExpiresIn);
        var handler = new JsonWebTokenHandler();
        var validation = await handler.ValidateTokenAsync(login.AccessToken, new TokenValidationParameters
        {
            ValidIssuer = "login-tests",
            ValidAudience = "login-api-tests",
            IssuerSigningKey = new SymmetricSecurityKey(signingKey),
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
        });
        Assert.True(validation.IsValid, validation.Exception?.Message);
        Assert.Equal(user.Id.ToString(), validation.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
        Assert.Equal(role.ToString(), validation.ClaimsIdentity.FindFirst("role")?.Value);
        var token = handler.ReadJsonWebToken(login.AccessToken);
        Assert.Equal(TimeSpan.FromSeconds(login.ExpiresIn), token.ValidTo - token.IssuedAt);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(login.TokenType, login.AccessToken);
        using var protectedResponse = await client.GetAsync($"/api/v1/users/{user.Id}");
        Assert.Equal(HttpStatusCode.OK, protectedResponse.StatusCode);

        using var directoryResponse = await client.GetAsync("/api/v1/users");
        Assert.Equal(expectedDirectoryStatus, directoryResponse.StatusCode);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("expired")]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("signature")]
    public async Task GetUser_WithMissingOrInvalidToken_ReturnsBearerChallenge(string failure)
    {
        var signingKey = RandomNumberGenerator.GetBytes(32);
        using var rootFactory = new WebApplicationFactory<Program>();
        using var factory = CreateFactory(rootFactory, null, signingKey);
        using var client = factory.CreateClient();
        var userId = Guid.NewGuid();

        if (failure != "missing")
        {
            var now = DateTime.UtcNow;
            var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = failure == "issuer" ? "another-issuer" : "login-tests",
                Audience = failure == "audience" ? "another-api" : "login-api-tests",
                IssuedAt = now.AddMinutes(-2),
                NotBefore = now.AddMinutes(-2),
                Expires = failure == "expired" ? now.AddMinutes(-1) : now.AddMinutes(1),
                Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = userId.ToString() },
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(failure == "signature" ? RandomNumberGenerator.GetBytes(32) : signingKey),
                    SecurityAlgorithms.HmacSha256)
            });
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await client.GetAsync($"/api/v1/users/{userId}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var challenge = Assert.Single(response.Headers.WwwAuthenticate);
        Assert.Equal("Bearer", challenge.Scheme);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Login_WithInvalidCredentials_ReturnsGenericUnauthorized(bool exists, bool hasPassword)
    {
        var user = exists ? CreateUser() : null;
        if (hasPassword && user is not null)
        {
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, "a different password");
        }

        using var rootFactory = new WebApplicationFactory<Program>();
        using var factory = CreateFactory(rootFactory, user, RandomNumberGenerator.GetBytes(32));
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = Email, password = Password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Invalid email or password", problem?.Title);
    }

    private static User CreateUser()
    {
        return new User { Id = Guid.NewGuid(), Name = "Alice", Email = Email };
    }

    private static WebApplicationFactory<Program> CreateFactory(
        WebApplicationFactory<Program> factory, User? user, byte[] signingKey)
    {
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        users.Setup(repository => repository.GetByEmailAsync(Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        if (user is not null)
        {
            users.Setup(repository => repository.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        }

        if (user?.Role == UserRole.Admin)
        {
            users.Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new[] { user });
        }

        return factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=localhost;Database=Unused;Integrated Security=true");
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(signingKey));
            builder.UseSetting("Jwt:Issuer", "login-tests");
            builder.UseSetting("Jwt:Audience", "login-api-tests");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IUserRepository>();
                services.AddSingleton(users.Object);
            });
        });
    }
}
