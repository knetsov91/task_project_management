using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using ProjectTaskManagement.Api.DTOs.Tasks;
using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Enums;
using ProjectTaskManagement.Core.Exceptions;
using ProjectTaskManagement.Core.Services;

namespace ProjectTaskManagement.Api.Controllers;

[ApiController]
[Route("api/v1/tasks")]
public class TasksController(TaskService taskService) : ControllerBase
{
    [HttpGet("~/api/v1/projects/{projectId:guid}/tasks")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByProjectIdAsync(
        Guid projectId,
        [FromQuery, Range(1, int.MaxValue)] int? page,
        [FromQuery, Range(1, 100)] int? pageSize,
        [FromQuery, EnumDataType(typeof(TaskItemStatus))] TaskItemStatus? status,
        [FromQuery, MaxLength(200)] string? search,
        CancellationToken cancellationToken)
    {
        search = search?.Trim();
        if (page.HasValue || pageSize.HasValue || status.HasValue || !string.IsNullOrEmpty(search))
        {
            var requestedPage = page ?? (pageSize.HasValue || !string.IsNullOrEmpty(search) ? 1 : (int?)null);
            var requestedSize = pageSize ?? 20;
            var result = await taskService.QueryByProjectIdAsync(
                projectId, status, requestedPage, requestedSize, search, cancellationToken);
            if (result is null)
            {
                return ProjectNotFound(projectId);
            }

            var items = result.Value.Items.Select(ToResponse).ToArray();
            if (requestedPage is null)
            {
                return Ok(items);
            }

            return Ok(new { items, page = requestedPage.Value, pageSize = requestedSize, totalCount = result.Value.TotalCount });
        }

        var tasks = await taskService.GetByProjectIdAsync(projectId, cancellationToken);

        if (tasks is null)
        {
            return ProjectNotFound(projectId);
        }

        return Ok(tasks.Select(ToResponse).ToArray());
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponse>> GetByIdAsync(
        Guid id, CancellationToken cancellationToken)
    {
        var task = await taskService.GetByIdAsync(id, cancellationToken);

        if (task is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound,
                title: "Task not found", detail: $"No task with ID '{id}' exists.");
        }

        return Ok(ToResponse(task));
    }

    [HttpPost("~/api/v1/projects/{projectId:guid}/tasks")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponse>> CreateAsync(
        Guid projectId, CreateTaskRequest request, CancellationToken cancellationToken)
    {
        if (projectId == Guid.Empty)
        {
            ModelState.AddModelError(nameof(projectId), "A task project is required.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var task = await taskService.CreateAsync(projectId, request.Title, request.Description,
                request.Priority, request.DueDate, request.AssignedToId, cancellationToken);

            if (task is null)
            {
                return Problem(statusCode: StatusCodes.Status404NotFound,
                    title: "Project not found", detail: $"No project with ID '{projectId}' exists.");
            }

            return Created($"{Request.PathBase}/api/v1/tasks/{task.Id}", ToResponse(task));
        }
        catch (UserNotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound,
                title: "Task assignee not found", detail: exception.Message);
        }
    }

    private ObjectResult ProjectNotFound(Guid projectId) =>
        Problem(statusCode: StatusCodes.Status404NotFound,
            title: "Project not found", detail: $"No project with ID '{projectId}' exists.");

    private static TaskResponse ToResponse(TaskItem task) => new()
    {
        Id = task.Id,
        ProjectId = task.ProjectId,
        AssignedToId = task.AssignedToId,
        Title = task.Title,
        Description = task.Description,
        Status = task.Status,
        Priority = task.Priority,
        DueDate = task.DueDate,
        CreatedAt = task.CreatedAt
    };
}
