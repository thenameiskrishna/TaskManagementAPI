using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagementAPI.Common;
using TaskManagementAPI.DTOs;
using TaskManagementAPI.Helpers;
using TaskManagementAPI.Services.Interfaces;

namespace TaskManagementAPI.Controllers;

[Authorize]
[Route("api")]
[Produces("application/json")]
public class TasksController(ITaskService taskService) : ApiControllerBase
{
    /// <summary>Get all tasks assigned to the current user (across all projects).</summary>
    [HttpGet("tasks/my")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<TaskDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyTasks([FromQuery] PaginationParams pagination, CancellationToken ct)
    {
        var result = await taskService.GetMyTasksAsync(CurrentUserId, pagination, ct);
        return Ok(ApiResponse<PagedResult<TaskDto>>.Ok(result));
    }

    /// <summary>Get a specific task by ID.</summary>
    [HttpGet("tasks/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var task = await taskService.GetByIdAsync(id, CurrentUserId, ct);
        return Ok(ApiResponse<TaskDto>.Ok(task));
    }

    /// <summary>
    /// Get all tasks in a project with optional filtering and pagination.
    /// Supports filtering by status, priority, assignee, overdue, and tags.
    /// </summary>
    [HttpGet("projects/{projectId:guid}/tasks")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<TaskDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByProject(
        Guid projectId,
        [FromQuery] PaginationParams pagination,
        [FromQuery] TaskFilterParams? filter,
        CancellationToken ct)
    {
        var result = await taskService.GetByProjectAsync(projectId, pagination, filter, CurrentUserId, ct);
        return Ok(ApiResponse<PagedResult<TaskDto>>.Ok(result));
    }

    /// <summary>Create a new task inside a project.</summary>
    [HttpPost("projects/{projectId:guid}/tasks")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(Guid projectId, [FromBody] CreateTaskRequest request, CancellationToken ct)
    {
        var task = await taskService.CreateAsync(projectId, request, CurrentUserId, ct);
        return CreatedAtAction(nameof(GetById), new { id = task.Id },
            ApiResponse<TaskDto>.Created(task));
    }

    /// <summary>Update task details (title, description, priority, assignee, etc.).</summary>
    [HttpPut("tasks/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTaskRequest request, CancellationToken ct)
    {
        var task = await taskService.UpdateAsync(id, request, CurrentUserId, ct);
        return Ok(ApiResponse<TaskDto>.Ok(task, "Task updated successfully."));
    }

    /// <summary>
    /// Update only the status of a task. This is the primary workflow action
    /// (e.g. move from InProgress → InReview → Done).
    /// </summary>
    [HttpPatch("tasks/{id:guid}/status")]
    [ProducesResponseType(typeof(ApiResponse<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateTaskStatusRequest request, CancellationToken ct)
    {
        var task = await taskService.UpdateStatusAsync(id, request, CurrentUserId, ct);
        return Ok(ApiResponse<TaskDto>.Ok(task, $"Task status updated to {request.Status}."));
    }

    /// <summary>Delete a task. Only the project owner or task creator can delete.</summary>
    [HttpDelete("tasks/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await taskService.DeleteAsync(id, CurrentUserId, ct);
        return NoContent();
    }

    /// <summary>
    /// Get analytics for a project: completion %, tasks by status, tasks by priority, overdue count.
    /// </summary>
    [HttpGet("projects/{projectId:guid}/analytics")]
    [ProducesResponseType(typeof(ApiResponse<ProjectAnalyticsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAnalytics(Guid projectId, CancellationToken ct)
    {
        var analytics = await taskService.GetProjectAnalyticsAsync(projectId, CurrentUserId, ct);
        return Ok(ApiResponse<ProjectAnalyticsDto>.Ok(analytics));
    }
}
