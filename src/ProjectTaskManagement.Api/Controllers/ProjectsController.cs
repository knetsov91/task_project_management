using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using ProjectTaskManagement.Api.DTOs.Projects;
using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Exceptions;
using ProjectTaskManagement.Core.Services;

namespace ProjectTaskManagement.Api.Controllers;

[ApiController]
[Route("api/v1/projects")]
public class ProjectsController(ProjectService projectService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAllAsync(
        [FromQuery, Range(1, int.MaxValue)] int? page,
        [FromQuery, Range(1, 100)] int? pageSize,
        [FromQuery, MaxLength(200)] string? search,
        CancellationToken cancellationToken)
    {
        if (page.HasValue || pageSize.HasValue || !string.IsNullOrWhiteSpace(search))
        {
            return await GetPageAsync(null, page ?? 1, pageSize ?? 20, search?.Trim(), cancellationToken);
        }

        var projects = await projectService.GetAllAsync(cancellationToken);

        return Ok(projects.Select(ToResponse).ToArray());
    }

    [HttpGet("~/api/v1/users/{userId:guid}/projects")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByOwnerIdAsync(
        Guid userId,
        [FromQuery, Range(1, int.MaxValue)] int? page,
        [FromQuery, Range(1, 100)] int? pageSize,
        [FromQuery, MaxLength(200)] string? search,
        CancellationToken cancellationToken)
    {
        if (page.HasValue || pageSize.HasValue || !string.IsNullOrWhiteSpace(search))
        {
            return await GetPageAsync(userId, page ?? 1, pageSize ?? 20, search?.Trim(), cancellationToken);
        }

        var projects = await projectService.GetByOwnerIdAsync(userId, cancellationToken);

        if (projects is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "User not found",
                detail: $"No user with ID '{userId}' exists.");
        }

        return Ok(projects.Select(ToResponse).ToArray());
    }

    private async Task<IActionResult> GetPageAsync(
        Guid? ownerId, int page, int pageSize, string? search, CancellationToken cancellationToken)
    {
        var result = await projectService.GetPageAsync(ownerId, page, pageSize, search, cancellationToken);
        if (result is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound,
                title: "User not found", detail: $"No user with ID '{ownerId}' exists.");
        }

        return Ok(new
        {
            items = result.Value.Items.Select(ToResponse).ToArray(),
            page,
            pageSize,
            totalCount = result.Value.TotalCount
        });
    }

    private static ProjectResponse ToResponse(Project project) => new()
    {
        Id = project.Id,
        Name = project.Name,
        Description = project.Description,
        OwnerId = project.OwnerId,
        CreatedAt = project.CreatedAt
    };

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectResponse>> GetByIdAsync(
        Guid id, CancellationToken cancellationToken)
    {
        var project = await projectService.GetByIdAsync(id, cancellationToken);

        if (project is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Project not found",
                detail: $"No project with ID '{id}' exists.");
        }

        return Ok(new ProjectResponse
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            OwnerId = project.OwnerId,
            CreatedAt = project.CreatedAt
        });
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!await projectService.DeleteAsync(id, cancellationToken))
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Project not found",
                detail: $"No project with ID '{id}' exists.");
        }

        return NoContent();
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectResponse>> UpdateAsync(
        Guid id, UpdateProjectRequest request, CancellationToken cancellationToken)
    {
        var subject = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (!Guid.TryParse(subject, out var userId) || userId == Guid.Empty)
        {
            return Challenge();
        }

        try
        {
            var project = await projectService.UpdateAsync(
                id, userId, request.Name, request.Description, cancellationToken);

            if (project is null)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Project not found",
                    detail: $"No project with ID '{id}' exists.");
            }

            return Ok(new ProjectResponse
            {
                Id = project.Id,
                Name = project.Name,
                Description = project.Description,
                OwnerId = project.OwnerId,
                CreatedAt = project.CreatedAt
            });
        }
        catch (ProjectEditForbiddenException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Project edit forbidden",
                detail: exception.Message);
        }
    }

    [HttpPost]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectResponse>> CreateAsync(
        CreateProjectRequest request, CancellationToken cancellationToken)
    {
        var project = await projectService.CreateAsync(
            request.Name, request.Description, request.OwnerId, cancellationToken);

        if (project is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Project owner not found",
                detail: $"No user with ID '{request.OwnerId}' exists.");
        }

        var response = new ProjectResponse
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            OwnerId = project.OwnerId,
            CreatedAt = project.CreatedAt
        };

        return Created($"{Request.PathBase}/api/v1/projects/{project.Id}", response);
    }
}
