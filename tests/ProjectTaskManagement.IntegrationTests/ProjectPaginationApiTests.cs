using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using ProjectTaskManagement.Api.Security;
using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Interfaces;

namespace ProjectTaskManagement.IntegrationTests;

public class ProjectPaginationApiTests
{
    [Theory]
    [InlineData(false, "?page=2&pageSize=10", 2, 10, null)]
    [InlineData(true, "?pageSize=5", 1, 5, null)]
    [InlineData(false, "?page=3", 3, 20, null)]
    [InlineData(true, "?search=%20Ready%20&page=2&pageSize=5", 2, 5, "Ready")]
    [InlineData(false, "?search=Plan", 1, 20, "Plan")]
    public async Task GetProjects_WithPagination_ReturnsPage(
        bool byOwner, string query, int page, int pageSize, string? search)
    {
        using var root = new WebApplicationFactory<Program>();
        var projects = new Mock<IProjectRepository>(MockBehavior.Strict);
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        var owner = new User { Id = Guid.NewGuid(), Name = "Owner", Email = "owner@example.com" };
        Guid? ownerId = byOwner ? owner.Id : null;
        var project = new Project { Id = Guid.NewGuid(), OwnerId = owner.Id, Name = "Project" };
        if (byOwner)
        {
            users.Setup(repository => repository.GetByIdAsync(owner.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(owner);
        }

        projects.Setup(repository => repository.GetPageAsync(ownerId, page, pageSize, search, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<Project>)new[] { project }, 25));
        using var factory = ConfigureFactory(root, projects, users);
        using var client = CreateClient(factory, owner);
        var route = byOwner ? $"/api/v1/users/{owner.Id}/projects" : "/api/v1/projects";

        using var response = await client.GetAsync(route + query);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(project.Id, payload.GetProperty("items")[0].GetProperty("id").GetGuid());
        Assert.Equal(page, payload.GetProperty("page").GetInt32());
        Assert.Equal(pageSize, payload.GetProperty("pageSize").GetInt32());
        Assert.Equal(25, payload.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?pageSize=101")]
    public async Task GetProjects_WithInvalidPagination_ReturnsBadRequest(string query)
    {
        using var root = new WebApplicationFactory<Program>();
        var projects = new Mock<IProjectRepository>(MockBehavior.Strict);
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        using var factory = ConfigureFactory(root, projects, users);
        using var client = CreateClient(factory, new User
        {
            Id = Guid.NewGuid(), Name = "Member", Email = "member@example.com"
        });

        using var response = await client.GetAsync("/api/v1/projects" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        projects.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetProjects_WithMissingOwner_ReturnsNotFound()
    {
        using var root = new WebApplicationFactory<Program>();
        var projects = new Mock<IProjectRepository>(MockBehavior.Strict);
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        var ownerId = Guid.NewGuid();
        users.Setup(repository => repository.GetByIdAsync(ownerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        using var factory = ConfigureFactory(root, projects, users);
        using var client = CreateClient(factory, new User
        {
            Id = Guid.NewGuid(), Name = "Member", Email = "member@example.com"
        });

        using var response = await client.GetAsync($"/api/v1/users/{ownerId}/projects?page=1");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        projects.VerifyNoOtherCalls();
    }

    private static WebApplicationFactory<Program> ConfigureFactory(
        WebApplicationFactory<Program> root, Mock<IProjectRepository> projects, Mock<IUserRepository> users)
    {
        return root.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection",
                "Server=localhost;Database=Unused;Integrated Security=true");
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IProjectRepository>();
                services.RemoveAll<IUserRepository>();
                services.AddSingleton(projects.Object);
                services.AddSingleton(users.Object);
            });
        });
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, User user)
    {
        var client = factory.CreateClient();
        var login = factory.Services.GetRequiredService<JwtTokenIssuer>().Issue(user);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(login.TokenType, login.AccessToken);
        return client;
    }
}
