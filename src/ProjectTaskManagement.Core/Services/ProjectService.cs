using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Exceptions;
using ProjectTaskManagement.Core.Interfaces;

namespace ProjectTaskManagement.Core.Services;

public class ProjectService(
    IProjectRepository projects,
    IUserRepository users,
    TimeProvider timeProvider)
{
    public Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return projects.GetAllAsync(cancellationToken);
    }

    public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return projects.GetByIdAsync(id, cancellationToken);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return projects.DeleteAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<Project>?> GetByOwnerIdAsync(
        Guid ownerId, CancellationToken cancellationToken = default)
    {
        if (await users.GetByIdAsync(ownerId, cancellationToken) is null)
        {
            return null;
        }

        return await projects.GetByOwnerIdAsync(ownerId, cancellationToken);
    }

    public async Task<(IReadOnlyList<Project> Items, int TotalCount)?> GetPageAsync(
        Guid? ownerId, int page, int pageSize, string? search, CancellationToken cancellationToken)
    {
        if (ownerId.HasValue && await users.GetByIdAsync(ownerId.Value, cancellationToken) is null)
        {
            return null;
        }

        return await projects.GetPageAsync(ownerId, page, pageSize, search, cancellationToken);
    }

    public async Task<Project?> UpdateAsync(
        Guid id,
        Guid userId,
        string name,
        string? description,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A signed-in user is required.", nameof(userId));
        }

        var project = await projects.GetByIdAsync(id, cancellationToken);

        if (project is null)
        {
            return null;
        }

        if (project.OwnerId != userId)
        {
            throw new ProjectEditForbiddenException();
        }

        project.Name = name.Trim();
        project.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        await projects.UpdateAsync(project, cancellationToken);

        return project;
    }

    public async Task<Project?> CreateAsync(
        string name,
        string? description,
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (ownerId == Guid.Empty)
        {
            throw new ArgumentException("A project owner is required.", nameof(ownerId));
        }

        if (await users.GetByIdAsync(ownerId, cancellationToken) is null)
        {
            return null;
        }

        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            OwnerId = ownerId,
            CreatedAt = timeProvider.GetUtcNow()
        };

        await projects.AddAsync(project, cancellationToken);

        return project;
    }
}
