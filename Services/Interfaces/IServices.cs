using TaskManagementAPI.DTOs;
using TaskManagementAPI.Entities;
using TaskManagementAPI.Helpers;

namespace TaskManagementAPI.Services.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress = null, CancellationToken ct = default);
}

public interface IUserService
{
    Task<UserDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<UserDto>> GetAllAsync(PaginationParams pagination, CancellationToken ct = default);
    Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest request, Guid requesterId, CancellationToken ct = default);
    Task DeactivateAsync(Guid id, Guid requesterId, CancellationToken ct = default);
}

public interface IProjectService
{
    Task<ProjectDto> GetByIdAsync(Guid id, Guid requesterId, CancellationToken ct = default);
    Task<PagedResult<ProjectDto>> GetAllAsync(Guid requesterId, PaginationParams pagination, CancellationToken ct = default);
    Task<ProjectDto> CreateAsync(CreateProjectRequest request, Guid ownerId, CancellationToken ct = default);
    Task<ProjectDto> UpdateAsync(Guid id, UpdateProjectRequest request, Guid requesterId, CancellationToken ct = default);
    Task DeleteAsync(Guid id, Guid requesterId, CancellationToken ct = default);
    Task AddMemberAsync(Guid projectId, AddMemberRequest request, Guid requesterId, CancellationToken ct = default);
    Task RemoveMemberAsync(Guid projectId, Guid userId, Guid requesterId, CancellationToken ct = default);
}

public interface ITaskService
{
    Task<TaskDto> GetByIdAsync(Guid id, Guid requesterId, CancellationToken ct = default);
    Task<PagedResult<TaskDto>> GetByProjectAsync(Guid projectId, PaginationParams pagination, TaskFilterParams? filter, Guid requesterId, CancellationToken ct = default);
    Task<PagedResult<TaskDto>> GetMyTasksAsync(Guid userId, PaginationParams pagination, CancellationToken ct = default);
    Task<TaskDto> CreateAsync(Guid projectId, CreateTaskRequest request, Guid creatorId, CancellationToken ct = default);
    Task<TaskDto> UpdateAsync(Guid id, UpdateTaskRequest request, Guid requesterId, CancellationToken ct = default);
    Task<TaskDto> UpdateStatusAsync(Guid id, UpdateTaskStatusRequest request, Guid requesterId, CancellationToken ct = default);
    Task DeleteAsync(Guid id, Guid requesterId, CancellationToken ct = default);
    Task<ProjectAnalyticsDto> GetProjectAnalyticsAsync(Guid projectId, Guid requesterId, CancellationToken ct = default);
}
