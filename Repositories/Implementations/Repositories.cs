using Microsoft.EntityFrameworkCore;
using TaskManagementAPI.Data;
using TaskManagementAPI.DTOs;
using TaskManagementAPI.Entities;
using TaskManagementAPI.Helpers;
using TaskManagementAPI.Repositories.Interfaces;
using TaskStatus = TaskManagementAPI.Entities.TaskStatus;

namespace TaskManagementAPI.Repositories.Implementations;

// ── User Repository ───────────────────────────────────────────────────────────

public class UserRepository(AppDbContext db) : IUserRepository
{
    public async Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        await db.Users.FirstOrDefaultAsync(u => u.Email == email.ToLower(), ct);

    public async Task<PagedResult<User>> GetAllAsync(PaginationParams pagination, CancellationToken ct = default)
    {
        var query = db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var search = pagination.Search.ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(search)
                                  || u.Email.ToLower().Contains(search));
        }

        query = pagination.SortBy?.ToLower() switch
        {
            "name" => pagination.SortDescending ? query.OrderByDescending(u => u.FullName) : query.OrderBy(u => u.FullName),
            "email" => pagination.SortDescending ? query.OrderByDescending(u => u.Email) : query.OrderBy(u => u.Email),
            _ => query.OrderByDescending(u => u.CreatedAt)
        };

        return await PaginationHelper.ToPagedResultAsync(query, pagination, ct);
    }

    public async Task<User> CreateAsync(User user, CancellationToken ct = default)
    {
        user.Email = user.Email.ToLower();
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return user;
    }

    public async Task<User> UpdateAsync(User user, CancellationToken ct = default)
    {
        db.Users.Update(user);
        await db.SaveChangesAsync(ct);
        return user;
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        await db.Users.AnyAsync(u => u.Email == email.ToLower(), ct);
}

// ── Project Repository ────────────────────────────────────────────────────────

public class ProjectRepository(AppDbContext db) : IProjectRepository
{
    public async Task<Project?> GetByIdAsync(Guid id, bool includeDetails = false, CancellationToken ct = default)
    {
        var query = db.Projects.AsNoTracking();
        if (includeDetails)
            query = query
                .Include(p => p.Owner)
                .Include(p => p.Tasks)
                .Include(p => p.Members).ThenInclude(m => m.User);
        return await query.FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<PagedResult<Project>> GetAllAsync(Guid? userId, PaginationParams pagination, CancellationToken ct = default)
    {
        var query = db.Projects
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.Tasks)
            .AsQueryable();

        if (userId.HasValue)
            query = query.Where(p => p.OwnerId == userId.Value
                || p.Members.Any(m => m.UserId == userId.Value));

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var s = pagination.Search.ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(s)
                                  || (p.Description != null && p.Description.ToLower().Contains(s)));
        }

        query = pagination.SortBy?.ToLower() switch
        {
            "name" => pagination.SortDescending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
            "deadline" => pagination.SortDescending ? query.OrderByDescending(p => p.Deadline) : query.OrderBy(p => p.Deadline),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        return await PaginationHelper.ToPagedResultAsync(query, pagination, ct);
    }

    public async Task<Project> CreateAsync(Project project, CancellationToken ct = default)
    {
        db.Projects.Add(project);
        await db.SaveChangesAsync(ct);
        return project;
    }

    public async Task<Project> UpdateAsync(Project project, CancellationToken ct = default)
    {
        project.UpdatedAt = DateTime.UtcNow;
        db.Projects.Update(project);
        await db.SaveChangesAsync(ct);
        return project;
    }

    public async Task DeleteAsync(Project project, CancellationToken ct = default)
    {
        db.Projects.Remove(project);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> IsUserMemberAsync(Guid projectId, Guid userId, CancellationToken ct = default) =>
        await db.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId == userId, ct)
        || await db.Projects.AnyAsync(p => p.Id == projectId && p.OwnerId == userId, ct);

    public async Task AddMemberAsync(ProjectMember member, CancellationToken ct = default)
    {
        db.ProjectMembers.Add(member);
        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveMemberAsync(Guid projectId, Guid userId, CancellationToken ct = default)
    {
        var member = await db.ProjectMembers
            .FirstOrDefaultAsync(m => m.ProjectId == projectId && m.UserId == userId, ct);
        if (member != null)
        {
            db.ProjectMembers.Remove(member);
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<ProjectMember?> GetMemberAsync(Guid projectId, Guid userId, CancellationToken ct = default) =>
        await db.ProjectMembers
            .FirstOrDefaultAsync(m => m.ProjectId == projectId && m.UserId == userId, ct);
}

// ── Task Repository ───────────────────────────────────────────────────────────

public class TaskRepository(AppDbContext db) : ITaskRepository
{
    public async Task<AppTask?> GetByIdAsync(Guid id, bool includeDetails = false, CancellationToken ct = default)
    {
        var query = db.Tasks.AsNoTracking();
        if (includeDetails)
            query = query
                .Include(t => t.Project)
                .Include(t => t.Assignee)
                .Include(t => t.CreatedBy);
        return await query.FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task<PagedResult<AppTask>> GetByProjectAsync(
        Guid projectId,
        PaginationParams pagination,
        TaskFilterParams? filter = null,
        CancellationToken ct = default)
    {
        var query = db.Tasks
            .AsNoTracking()
            .Include(t => t.Assignee)
            .Include(t => t.CreatedBy)
            .Where(t => t.ProjectId == projectId);

        if (filter != null)
        {
            if (filter.Status.HasValue) query = query.Where(t => t.Status == filter.Status);
            if (filter.Priority.HasValue) query = query.Where(t => t.Priority == filter.Priority);
            if (filter.AssigneeId.HasValue) query = query.Where(t => t.AssigneeId == filter.AssigneeId);
            if (filter.Overdue == true) query = query.Where(t => t.DueDate < DateTime.UtcNow && t.Status != TaskStatus.Done);
            if (!string.IsNullOrWhiteSpace(filter.Tags))
                query = query.Where(t => t.Tags != null && t.Tags.Contains(filter.Tags));
        }

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var s = pagination.Search.ToLower();
            query = query.Where(t => t.Title.ToLower().Contains(s)
                                  || (t.Description != null && t.Description.ToLower().Contains(s)));
        }

        query = pagination.SortBy?.ToLower() switch
        {
            "title" => pagination.SortDescending ? query.OrderByDescending(t => t.Title) : query.OrderBy(t => t.Title),
            "duedate" => pagination.SortDescending ? query.OrderByDescending(t => t.DueDate) : query.OrderBy(t => t.DueDate),
            "priority" => pagination.SortDescending ? query.OrderByDescending(t => t.Priority) : query.OrderBy(t => t.Priority),
            _ => query.OrderByDescending(t => t.CreatedAt)
        };

        return await PaginationHelper.ToPagedResultAsync(query, pagination, ct);
    }

    public async Task<PagedResult<AppTask>> GetAssignedToUserAsync(
        Guid userId, PaginationParams pagination, CancellationToken ct = default)
    {
        var query = db.Tasks
            .AsNoTracking()
            .Include(t => t.Project)
            .Include(t => t.CreatedBy)
            .Where(t => t.AssigneeId == userId && t.Status != TaskStatus.Done)
            .OrderBy(t => t.DueDate ?? DateTime.MaxValue)
            .ThenByDescending(t => t.Priority);

        return await PaginationHelper.ToPagedResultAsync(query, pagination, ct);
    }

    public async Task<AppTask> CreateAsync(AppTask task, CancellationToken ct = default)
    {
        db.Tasks.Add(task);
        await db.SaveChangesAsync(ct);
        return task;
    }

    public async Task<AppTask> UpdateAsync(AppTask task, CancellationToken ct = default)
    {
        task.UpdatedAt = DateTime.UtcNow;
        db.Tasks.Update(task);
        await db.SaveChangesAsync(ct);
        return task;
    }

    public async Task DeleteAsync(AppTask task, CancellationToken ct = default)
    {
        db.Tasks.Remove(task);
        await db.SaveChangesAsync(ct);
    }

    public async Task<ProjectAnalyticsDto> GetProjectAnalyticsAsync(Guid projectId, CancellationToken ct = default)
    {
        var project = await db.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == projectId, ct);

        var tasks = await db.Tasks
            .AsNoTracking()
            .Where(t => t.ProjectId == projectId)
            .ToListAsync(ct);

        var now = DateTime.UtcNow;

        return new ProjectAnalyticsDto(
            ProjectId: projectId,
            ProjectName: project?.Name ?? "Unknown",
            TotalTasks: tasks.Count,
            CompletedTasks: tasks.Count(t => t.Status == TaskStatus.Done),
            InProgressTasks: tasks.Count(t => t.Status == TaskStatus.InProgress),
            OverdueTasks: tasks.Count(t => t.DueDate < now && t.Status != TaskStatus.Done),
            CompletionPercentage: tasks.Count == 0 ? 0
                : Math.Round((double)tasks.Count(t => t.Status == TaskStatus.Done) / tasks.Count * 100, 1),
            TasksByPriority: tasks
                .GroupBy(t => t.Priority.ToString())
                .ToDictionary(g => g.Key, g => g.Count()),
            TasksByStatus: tasks
                .GroupBy(t => t.Status.ToString())
                .ToDictionary(g => g.Key, g => g.Count())
        );
    }
}

// ── Audit Repository ──────────────────────────────────────────────────────────

public class AuditRepository(AppDbContext db) : IAuditRepository
{
    public async Task LogAsync(AuditLog log, CancellationToken ct = default)
    {
        db.AuditLogs.Add(log);
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<AuditLog>> GetLogsAsync(
        Guid? entityId, PaginationParams pagination, CancellationToken ct = default)
    {
        var query = db.AuditLogs.AsNoTracking();
        if (entityId.HasValue)
            query = query.Where(a => a.EntityId == entityId.Value);
        query = query.OrderByDescending(a => a.Timestamp);
        return await PaginationHelper.ToPagedResultAsync(query, pagination, ct);
    }
}
