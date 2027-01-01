using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using ProjectTaskManagement.Api.Security;
using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Enums;
using ProjectTaskManagement.Core.Interfaces;

namespace ProjectTaskManagement.IntegrationTests;

public class TaskListQueryApiTests
{
    [Theory]
    [InlineData("?page=2&pageSize=10", null, 2, 10, null)]
    [InlineData("?status=1", TaskItemStatus.InProgress, null, 20, null)]
    [InlineData("?status=1&pageSize=5", TaskItemStatus.InProgress, 1, 5, null)]
    [InlineData("?search=Review", null, 1, 20, "Review")]
    [InlineData("?status=0&search=%20bug%20&page=2&pageSize=5", TaskItemStatus.Todo, 2, 5, "bug")]
    public async Task GetProjectTasks_WithQuery_ReturnsRequestedShape(
        string query, TaskItemStatus? status, int? page, int pageSize, string? search)
    {
        using var factory = new TaskApiFactory();
        using var client = factory.CreateAuthenticatedClient();
        var projectId = Guid.NewGuid();
        var task = new TaskItem { Id = Guid.NewGuid(), ProjectId = projectId, Title = "Task" };
        factory.Projects.Setup(repository => repository.GetByIdAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Project { Id = projectId, Name = "Project" });
        factory.Tasks.Setup(repository => repository.QueryByProjectIdAsync(
                projectId, status, page, pageSize, search, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<TaskItem>)new[] { task }, page.HasValue ? (int?)11 : null));

        using var response = await client.GetAsync($"/api/v1/projects/{projectId}/tasks{query}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var items = page.HasValue ? payload.GetProperty("items") : payload;
        Assert.Equal(task.Id, items[0].GetProperty("id").GetGuid());
        if (page.HasValue)
        {
            Assert.Equal(page.Value, payload.GetProperty("page").GetInt32());
            Assert.Equal(pageSize, payload.GetProperty("pageSize").GetInt32());
            Assert.Equal(11, payload.GetProperty("totalCount").GetInt32());
        }
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?pageSize=101")]
    [InlineData("?status=99")]
    public async Task GetProjectTasks_WithInvalidQuery_ReturnsBadRequest(string query)
    {
        using var factory = new TaskApiFactory();
        using var client = factory.CreateAuthenticatedClient();

        using var response = await client.GetAsync($"/api/v1/projects/{Guid.NewGuid()}/tasks{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        factory.Projects.VerifyNoOtherCalls();
        factory.Tasks.VerifyNoOtherCalls();
    }

    private class TaskApiFactory : WebApplicationFactory<Program>
    {
        public static readonly DateTimeOffset Now = new(2026, 11, 8, 10, 0, 0, TimeSpan.Zero);
        public Mock<ITaskRepository> Tasks { get; } = new(MockBehavior.Strict);
        public Mock<IProjectRepository> Projects { get; } = new(MockBehavior.Strict);
        public Mock<IUserRepository> Users { get; } = new(MockBehavior.Strict);

        public HttpClient CreateAuthenticatedClient()
        {
            var client = CreateClient();
            var issuer = new JwtTokenIssuer(Services.GetRequiredService<JwtSettings>(), TimeProvider.System);
            var login = issuer.Issue(new User { Id = Guid.NewGuid(), Name = "Test user", Email = "test@example.com" });
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(login.TokenType, login.AccessToken);
            return client;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection",
                "Server=localhost;Database=Unused;Integrated Security=true;TrustServerCertificate=true");
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ITaskRepository>();
                services.RemoveAll<IProjectRepository>();
                services.RemoveAll<IUserRepository>();
                services.RemoveAll<TimeProvider>();
                services.AddSingleton(Tasks.Object);
                services.AddSingleton(Projects.Object);
                services.AddSingleton(Users.Object);
                var clock = new Mock<TimeProvider>();
                clock.Setup(provider => provider.GetUtcNow()).Returns(Now);
                services.AddSingleton(clock.Object);
            });
        }
    }
}
