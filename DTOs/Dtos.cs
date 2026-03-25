using System.ComponentModel.DataAnnotations;
using TaskManagementAPI.Entities;
using TaskStatus = TaskManagementAPI.Entities.TaskStatus;

namespace TaskManagementAPI.DTOs;

// ── Auth ──────────────────────────────────────────────────────────────────────

public record RegisterRequest(
    [Required, MaxLength(120)] string FullName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string Password
);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    UserDto User
);

// ── User ──────────────────────────────────────────────────────────────────────

public record UserDto(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt
);

public record UpdateUserRequest(
    [Required, MaxLength(120)] string FullName
);

// ── Project ───────────────────────────────────────────────────────────────────

public record CreateProjectRequest(
    [Required, MaxLength(200)] string Name,
    string? Description,
    DateTime? Deadline
);

public record UpdateProjectRequest(
    [Required, MaxLength(200)] string Name,
    string? Description,
    DateTime? Deadline,
    ProjectStatus Status
);

public record ProjectDto(
    Guid Id,
    string Name,
    string? Description,
    string Status,
    DateTime? Deadline,
    DateTime CreatedAt,
    UserDto Owner,
    int TaskCount,
    int CompletedTaskCount
);

public record ProjectSummaryDto(
    Guid Id,
    string Name,
    string Status,
    DateTime? Deadline,
    int TaskCount
);

public record AddMemberRequest(
    [Required] Guid UserId,
    ProjectRole ProjectRole = ProjectRole.Contributor
);

// ── Task ──────────────────────────────────────────────────────────────────────

public record CreateTaskRequest(
    [Required, MaxLength(300)] string Title,
    string? Description,
    TaskPriority Priority = TaskPriority.Medium,
    DateTime? DueDate = null,
    Guid? AssigneeId = null,
    int? EstimatedHours = null,
    string? Tags = null
);

public record UpdateTaskRequest(
    [Required, MaxLength(300)] string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? DueDate,
    Guid? AssigneeId,
    int? EstimatedHours,
    string? Tags
);

public record UpdateTaskStatusRequest(
    [Required] TaskStatus Status
);

public record TaskDto(
    Guid Id,
    string Title,
    string? Description,
    string Status,
    string Priority,
    DateTime? DueDate,
    int? EstimatedHours,
    string? Tags,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? CompletedAt,
    Guid ProjectId,
    string ProjectName,
    UserDto? Assignee,
    UserDto CreatedBy
);

public record TaskSummaryDto(
    Guid Id,
    string Title,
    string Status,
    string Priority,
    DateTime? DueDate,
    string? AssigneeName
);

// ── Task Filter ───────────────────────────────────────────────────────────────

public record TaskFilterParams(
    TaskStatus? Status = null,
    TaskPriority? Priority = null,
    Guid? AssigneeId = null,
    bool? Overdue = null,
    string? Tags = null
);

// ── Analytics ─────────────────────────────────────────────────────────────────

public record ProjectAnalyticsDto(
    Guid ProjectId,
    string ProjectName,
    int TotalTasks,
    int CompletedTasks,
    int InProgressTasks,
    int OverdueTasks,
    double CompletionPercentage,
    Dictionary<string, int> TasksByPriority,
    Dictionary<string, int> TasksByStatus
);
