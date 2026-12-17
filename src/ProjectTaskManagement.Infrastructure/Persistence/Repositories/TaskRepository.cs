using Microsoft.EntityFrameworkCore;
using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Enums;
using ProjectTaskManagement.Core.Interfaces;

namespace ProjectTaskManagement.Infrastructure.Persistence.Repositories;

public class TaskRepository(AppDbContext dbContext) : ITaskRepository
{
    public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Tasks.AsNoTracking()
            .SingleOrDefaultAsync(task => task.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<TaskItem>> GetByProjectIdAsync(
        Guid projectId, CancellationToken cancellationToken = default)
    {
        return await ProjectTasks(projectId).ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<TaskItem> Items, int? TotalCount)> QueryByProjectIdAsync(
        Guid projectId, TaskItemStatus? status, int? page, int pageSize, CancellationToken cancellationToken)
    {
        var query = ProjectTasks(projectId);
        if (status is TaskItemStatus requestedStatus)
        {
            query = query.Where(task => task.Status == requestedStatus);
        }

        if (page is null)
        {
            return (await query.ToListAsync(cancellationToken), null);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var offset = ((long)page.Value - 1) * pageSize;
        if (offset >= totalCount)
        {
            return (Array.Empty<TaskItem>(), totalCount);
        }

        var items = await query.Skip((int)offset).Take(pageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    private IQueryable<TaskItem> ProjectTasks(Guid projectId)
    {
        return dbContext.Tasks.AsNoTracking()
            .Where(task => task.ProjectId == projectId)
            .OrderBy(task => task.CreatedAt).ThenBy(task => task.Id);
    }

    public async Task<IReadOnlyList<TaskItem>> GetByAssigneeIdAsync(
        Guid assigneeId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks.AsNoTracking()
            .Where(task => task.AssignedToId == assigneeId)
            .OrderBy(task => task.CreatedAt).ThenBy(task => task.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        dbContext.Tasks.Add(task);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        dbContext.Tasks.Update(task);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
