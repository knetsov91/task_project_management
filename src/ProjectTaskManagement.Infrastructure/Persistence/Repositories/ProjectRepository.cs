using Microsoft.EntityFrameworkCore;
using ProjectTaskManagement.Core.Entities;
using ProjectTaskManagement.Core.Interfaces;

namespace ProjectTaskManagement.Infrastructure.Persistence.Repositories;

public class ProjectRepository(AppDbContext dbContext) : IProjectRepository
{
    public async Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects.AsNoTracking()
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Projects.AsNoTracking()
            .SingleOrDefaultAsync(project => project.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Project>> GetByOwnerIdAsync(
        Guid ownerId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects.AsNoTracking()
            .Where(project => project.OwnerId == ownerId)
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Project> Items, int TotalCount)> GetPageAsync(
        Guid? ownerId, int page, int pageSize, string? search, CancellationToken cancellationToken)
    {
        var query = dbContext.Projects.AsNoTracking();
        if (ownerId.HasValue)
        {
            query = query.Where(project => project.OwnerId == ownerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(project =>
                EF.Functions.Collate(project.Name, "Latin1_General_100_CI_AS").Contains(search) ||
                (project.Description != null &&
                 EF.Functions.Collate(project.Description, "Latin1_General_100_CI_AS").Contains(search)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var offset = ((long)page - 1) * pageSize;
        if (offset >= totalCount)
        {
            return (Array.Empty<Project>(), totalCount);
        }

        var items = await query.OrderBy(project => project.Name).ThenBy(project => project.Id)
            .Skip((int)offset).Take(pageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public async Task AddAsync(Project project, CancellationToken cancellationToken = default)
    {
        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Project project, CancellationToken cancellationToken = default)
    {
        var entry = dbContext.Projects.Attach(project);
        entry.Property(value => value.Name).IsModified = true;
        entry.Property(value => value.Description).IsModified = true;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var deletedCount = await dbContext.Projects
            .Where(project => project.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        return deletedCount > 0;
    }
}
