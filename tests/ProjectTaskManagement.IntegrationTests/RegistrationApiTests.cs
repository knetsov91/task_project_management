using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Interfaces;

namespace ProjectTaskManagement.IntegrationTests;

public class RegistrationApiTests
{
    [Fact]
    public async Task Register_WithValidRequest_PersistsVerifiableHashAndReturnsPublicUser()
    {
        const string password = "test password for registration";
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        users.Setup(repository => repository.EmailExistsAsync("ALICE@EXAMPLE.COM", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        User? saved = null;
        users.Setup(repository => repository.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, _) => saved = user)
            .Returns(Task.CompletedTask);
        using var rootFactory = new WebApplicationFactory<Program>();
        using var factory = rootFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=localhost;Database=Unused;Integrated Security=true");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IUserRepository>();
                services.AddSingleton(users.Object);
            });
        });
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            name = "Alice",
            email = "Alice@example.com",
            password
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(saved);
        Assert.Equal("ALICE@EXAMPLE.COM", saved.NormalizedEmail);
        Assert.NotNull(saved.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success,
            new PasswordHasher<User>().VerifyHashedPassword(saved, saved.PasswordHash, password));
        Assert.Equal($"/api/v1/users/{saved.Id}", response.Headers.Location?.OriginalString);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(saved.Id, body.RootElement.GetProperty("id").GetGuid());
        Assert.False(body.RootElement.TryGetProperty("password", out _));
        Assert.False(body.RootElement.TryGetProperty("passwordHash", out _));
    }
}
