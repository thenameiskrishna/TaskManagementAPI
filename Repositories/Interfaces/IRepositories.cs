using TaskManagementAPI.DTOs;
using TaskManagementAPI.Entities;
using TaskManagementAPI.Helpers;
using TaskStatus = TaskManagementAPI.Entities.TaskStatus;

namespace TaskManagementAPI.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<PagedResult<User>> GetAllAsync(PaginationParams pagination, CancellationToken ct = default);
    Task<User> CreateAsync(User user, CancellationToken ct = default);
    Task<User> UpdateAsync(User user, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
}

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(Guid id, bool includeDetails = false, CancellationToken ct = default);
    Task<PagedResult<Project>> GetAllAsync(Guid? userId, PaginationParams pagination, CancellationToken ct = default);
    Task<Project> CreateAsync(Project project, CancellationToken ct = default);
    Task<Project> UpdateAsync(Project project, CancellationToken ct = default);
    Task DeleteAsync(Project project, CancellationToken ct = default);
    Task<bool> IsUserMemberAsync(Guid projectId, Guid userId, CancellationToken ct = default);
    Task AddMemberAsync(ProjectMember member, CancellationToken ct = default);
    Task RemoveMemberAsync(Guid projectId, Guid userId, CancellationToken ct = default);
    Task<ProjectMember?> GetMemberAsync(Guid projectId, Guid userId, CancellationToken ct = default);
}

public interface ITaskRepository
{
    Task<AppTask?> GetByIdAsync(Guid id, bool includeDetails = false, CancellationToken ct = default);
    Task<PagedResult<AppTask>> GetByProjectAsync(Guid projectId, PaginationParams pagination, TaskFilterParams? filter = null, CancellationToken ct = default);
    Task<PagedResult<AppTask>> GetAssignedToUserAsync(Guid userId, PaginationParams pagination, CancellationToken ct = default);
    Task<AppTask> CreateAsync(AppTask task, CancellationToken ct = default);
    Task<AppTask> UpdateAsync(AppTask task, CancellationToken ct = default);
    Task DeleteAsync(AppTask task, CancellationToken ct = default);
    Task<ProjectAnalyticsDto> GetProjectAnalyticsAsync(Guid projectId, CancellationToken ct = default);
}

public interface IAuditRepository
{
    Task LogAsync(AuditLog log, CancellationToken ct = default);
    Task<PagedResult<AuditLog>> GetLogsAsync(Guid? entityId, PaginationParams pagination, CancellationToken ct = default);
}
