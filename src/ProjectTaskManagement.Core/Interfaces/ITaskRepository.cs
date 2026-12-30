using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Enums;

namespace ProjectTaskManagement.Core.Interfaces;

public interface ITaskRepository
{
    Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskItem>> GetByProjectIdAsync(
        Guid projectId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<TaskItem> Items, int? TotalCount)> QueryByProjectIdAsync(
        Guid projectId, TaskItemStatus? status, int? page, int pageSize, string? search, CancellationToken cancellationToken);

    Task<IReadOnlyList<TaskItem>> GetByAssigneeIdAsync(
        Guid assigneeId, CancellationToken cancellationToken = default);

    Task AddAsync(TaskItem task, CancellationToken cancellationToken = default);

    Task UpdateAsync(TaskItem task, CancellationToken cancellationToken = default);
}
