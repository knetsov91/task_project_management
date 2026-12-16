using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using ProjectTaskManagement.Api.DTOs.Projects;
using ProjectTaskManagement.Api.Security;
using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Interfaces;

namespace ProjectTaskManagement.IntegrationTests;

public class ProjectEditApiTests
{
    [Theory]
    [InlineData(true, true, HttpStatusCode.OK)]
    [InlineData(true, false, HttpStatusCode.Forbidden)]
    [InlineData(false, false, HttpStatusCode.NotFound)]
    public async Task EditProject_UsesStoredOwnerToAuthorizeUpdate(
        bool projectExists, bool isOwner, HttpStatusCode expectedStatus)
    {
        var caller = new User { Id = Guid.NewGuid(), Name = "Alice", Email = "alice@example.com" };
        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = "Original",
            OwnerId = isOwner ? caller.Id : Guid.NewGuid()
        };
        var ownerId = project.OwnerId;
        var projects = new Mock<IProjectRepository>(MockBehavior.Strict);
        projects.Setup(repository => repository.GetByIdAsync(project.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(projectExists ? project : null);
        if (isOwner)
        {
            projects.Setup(repository => repository.UpdateAsync(project, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
        }

        using var rootFactory = new WebApplicationFactory<Program>();
        using var factory = rootFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection",
                "Server=localhost;Database=Unused;Integrated Security=true");
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IProjectRepository>();
                services.AddSingleton(projects.Object);
            });
        });
        using var client = factory.CreateClient();
        var login = factory.Services.GetRequiredService<JwtTokenIssuer>().Issue(caller);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(login.TokenType, login.AccessToken);

        using var response = await client.PutAsJsonAsync($"/api/v1/projects/{project.Id}", new
        {
            name = "Updated",
            ownerId = isOwner ? Guid.NewGuid() : caller.Id
        });

        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal(ownerId, project.OwnerId);
        projects.Verify(repository => repository.UpdateAsync(project, It.IsAny<CancellationToken>()),
            isOwner ? Times.Once() : Times.Never());

        if (isOwner)
        {
            var updated = await response.Content.ReadFromJsonAsync<ProjectResponse>();
            Assert.NotNull(updated);
            Assert.Equal("Updated", updated.Name);
            Assert.Equal(ownerId, updated.OwnerId);
        }
        else
        {
            Assert.Equal("Original", project.Name);
        }
    }
}
