using TaskManagementAPI.Common;
using TaskManagementAPI.DTOs;
using TaskManagementAPI.Entities;
using TaskManagementAPI.Helpers;
using TaskManagementAPI.Repositories.Interfaces;
using TaskManagementAPI.Services.Interfaces;
using TaskStatus = TaskManagementAPI.Entities.TaskStatus;

namespace TaskManagementAPI.Services.Implementations;

public class TaskService(
    ITaskRepository taskRepo,
    IProjectRepository projectRepo,
    IUserRepository userRepo,
    IAuditRepository auditRepo,
    ILogger<TaskService> logger) : ITaskService
{
    public async Task<TaskDto> GetByIdAsync(Guid id, Guid requesterId, CancellationToken ct = default)
    {
        var task = await taskRepo.GetByIdAsync(id, includeDetails: true, ct)
            ?? throw new NotFoundException(nameof(AppTask), id);

        await EnsureProjectAccess(task.ProjectId, requesterId, ct);
        return MapToDto(task);
    }

    public async Task<PagedResult<TaskDto>> GetByProjectAsync(
        Guid projectId,
        PaginationParams pagination,
        TaskFilterParams? filter,
        Guid requesterId,
        CancellationToken ct = default)
    {
        await EnsureProjectAccess(projectId, requesterId, ct);

        var result = await taskRepo.GetByProjectAsync(projectId, pagination, filter, ct);
        return new PagedResult<TaskDto>
        {
            Items = result.Items.Select(MapToDto),
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize
        };
    }

    public async Task<PagedResult<TaskDto>> GetMyTasksAsync(Guid userId, PaginationParams pagination, CancellationToken ct = default)
    {
        var result = await taskRepo.GetAssignedToUserAsync(userId, pagination, ct);
        return new PagedResult<TaskDto>
        {
            Items = result.Items.Select(MapToDto),
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize
        };
    }

    public async Task<TaskDto> CreateAsync(Guid projectId, CreateTaskRequest request, Guid creatorId, CancellationToken ct = default)
    {
        await EnsureProjectAccess(projectId, creatorId, ct);

        if (request.AssigneeId.HasValue)
        {
            var assignee = await userRepo.GetByIdAsync(request.AssigneeId.Value, ct)
                ?? throw new NotFoundException(nameof(User), request.AssigneeId.Value);

            var isMember = await projectRepo.IsUserMemberAsync(projectId, request.AssigneeId.Value, ct);
            if (!isMember)
                throw new BadRequestException("Assignee must be a member of the project.");
        }

        var task = new AppTask
        {
            Title = request.Title,
            Description = request.Description,
            Priority = request.Priority,
            DueDate = request.DueDate,
            AssigneeId = request.AssigneeId,
            EstimatedHours = request.EstimatedHours,
            Tags = request.Tags,
            ProjectId = projectId,
            CreatedById = creatorId
        };

        await taskRepo.CreateAsync(task, ct);

        // Reload with navigation properties
        task = await taskRepo.GetByIdAsync(task.Id, includeDetails: true, ct)!;

        await auditRepo.LogAsync(new AuditLog
        {
            EntityName = nameof(AppTask),
            EntityId = task!.Id,
            Action = AuditAction.Create,
            NewValues = $"{{\"title\":\"{task.Title}\",\"priority\":\"{task.Priority}\",\"projectId\":\"{projectId}\"}}",
            PerformedById = creatorId
        }, ct);

        logger.LogInformation("Task '{Title}' created in project {ProjectId}", task.Title, projectId);
        return MapToDto(task);
    }

    public async Task<TaskDto> UpdateAsync(Guid id, UpdateTaskRequest request, Guid requesterId, CancellationToken ct = default)
    {
        var task = await taskRepo.GetByIdAsync(id, includeDetails: true, ct)
            ?? throw new NotFoundException(nameof(AppTask), id);

        await EnsureProjectAccess(task.ProjectId, requesterId, ct);

        var oldValues = $"{{\"title\":\"{task.Title}\",\"priority\":\"{task.Priority}\",\"assigneeId\":\"{task.AssigneeId}\"}}";

        if (request.AssigneeId.HasValue)
        {
            var isMember = await projectRepo.IsUserMemberAsync(task.ProjectId, request.AssigneeId.Value, ct);
            if (!isMember)
                throw new BadRequestException("Assignee must be a member of the project.");
        }

        task.Title = request.Title;
        task.Description = request.Description;
        task.Priority = request.Priority;
        task.DueDate = request.DueDate;
        task.AssigneeId = request.AssigneeId;
        task.EstimatedHours = request.EstimatedHours;
        task.Tags = request.Tags;

        await taskRepo.UpdateAsync(task, ct);

        await auditRepo.LogAsync(new AuditLog
        {
            EntityName = nameof(AppTask),
            EntityId = task.Id,
            Action = AuditAction.Update,
            OldValues = oldValues,
            NewValues = $"{{\"title\":\"{task.Title}\",\"priority\":\"{task.Priority}\",\"assigneeId\":\"{task.AssigneeId}\"}}",
            PerformedById = requesterId
        }, ct);

        task = await taskRepo.GetByIdAsync(task.Id, includeDetails: true, ct)!;
        return MapToDto(task!);
    }

    public async Task<TaskDto> UpdateStatusAsync(Guid id, UpdateTaskStatusRequest request, Guid requesterId, CancellationToken ct = default)
    {
        var task = await taskRepo.GetByIdAsync(id, includeDetails: true, ct)
            ?? throw new NotFoundException(nameof(AppTask), id);

        await EnsureProjectAccess(task.ProjectId, requesterId, ct);

        var oldStatus = task.Status;
        task.Status = request.Status;

        if (request.Status == TaskStatus.Done)
            task.CompletedAt = DateTime.UtcNow;
        else if (oldStatus == TaskStatus.Done)
            task.CompletedAt = null;

        await taskRepo.UpdateAsync(task, ct);

        await auditRepo.LogAsync(new AuditLog
        {
            EntityName = nameof(AppTask),
            EntityId = task.Id,
            Action = AuditAction.StatusChange,
            OldValues = $"{{\"status\":\"{oldStatus}\"}}",
            NewValues = $"{{\"status\":\"{task.Status}\"}}",
            ChangedFields = "Status",
            PerformedById = requesterId
        }, ct);

        logger.LogInformation("Task {Id} status changed: {Old} → {New}", id, oldStatus, task.Status);

        task = await taskRepo.GetByIdAsync(task.Id, includeDetails: true, ct)!;
        return MapToDto(task!);
    }

    public async Task DeleteAsync(Guid id, Guid requesterId, CancellationToken ct = default)
    {
        var task = await taskRepo.GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(AppTask), id);

        var project = await projectRepo.GetByIdAsync(task.ProjectId);
        bool isOwner = project?.OwnerId == requesterId;
        bool isCreator = task.CreatedById == requesterId;

        if (!isOwner && !isCreator)
            throw new ForbiddenException("Only the project owner or task creator can delete this task.");

        await taskRepo.DeleteAsync(task, ct);

        await auditRepo.LogAsync(new AuditLog
        {
            EntityName = nameof(AppTask),
            EntityId = task.Id,
            Action = AuditAction.Delete,
            OldValues = $"{{\"title\":\"{task.Title}\"}}",
            PerformedById = requesterId
        }, ct);
    }

    public async Task<ProjectAnalyticsDto> GetProjectAnalyticsAsync(Guid projectId, Guid requesterId, CancellationToken ct = default)
    {
        await EnsureProjectAccess(projectId, requesterId, ct);
        return await taskRepo.GetProjectAnalyticsAsync(projectId, ct);
    }

    // ── Private helpers ────────────────────────────────────────────────────────

    private async Task EnsureProjectAccess(Guid projectId, Guid userId, CancellationToken ct)
    {
        var exists = await projectRepo.GetByIdAsync(projectId, ct: ct);
        if (exists == null) throw new NotFoundException(nameof(Project), projectId);

        var isMember = await projectRepo.IsUserMemberAsync(projectId, userId, ct);
        if (!isMember) throw new ForbiddenException("You are not a member of this project.");
    }

    private static UserDto? MapUser(User? u) =>
        u == null ? null : new UserDto(u.Id, u.FullName, u.Email, u.Role.ToString(), u.IsActive, u.CreatedAt, u.LastLoginAt);

    private static TaskDto MapToDto(AppTask t) => new(
        Id: t.Id,
        Title: t.Title,
        Description: t.Description,
        Status: t.Status.ToString(),
        Priority: t.Priority.ToString(),
        DueDate: t.DueDate,
        EstimatedHours: t.EstimatedHours,
        Tags: t.Tags,
        CreatedAt: t.CreatedAt,
        UpdatedAt: t.UpdatedAt,
        CompletedAt: t.CompletedAt,
        ProjectId: t.ProjectId,
        ProjectName: t.Project?.Name ?? "",
        Assignee: MapUser(t.Assignee),
        CreatedBy: MapUser(t.CreatedBy) ?? new UserDto(t.CreatedById, "Unknown", "", "Unknown", false, DateTime.UtcNow, null)
    );
}
