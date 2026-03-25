using TaskManagementAPI.Common;
using TaskManagementAPI.DTOs;
using TaskManagementAPI.Entities;
using TaskManagementAPI.Helpers;
using TaskManagementAPI.Repositories.Interfaces;
using TaskManagementAPI.Services.Interfaces;

namespace TaskManagementAPI.Services.Implementations;

public class ProjectService(
    IProjectRepository projectRepo,
    IUserRepository userRepo,
    IAuditRepository auditRepo,
    ILogger<ProjectService> logger) : IProjectService
{
    public async Task<ProjectDto> GetByIdAsync(Guid id, Guid requesterId, CancellationToken ct = default)
    {
        var project = await projectRepo.GetByIdAsync(id, includeDetails: true, ct)
            ?? throw new NotFoundException(nameof(Project), id);

        var isMember = await projectRepo.IsUserMemberAsync(id, requesterId, ct);
        if (!isMember)
            throw new ForbiddenException("You are not a member of this project.");

        return MapToDto(project);
    }

    public async Task<PagedResult<ProjectDto>> GetAllAsync(Guid requesterId, PaginationParams pagination, CancellationToken ct = default)
    {
        var result = await projectRepo.GetAllAsync(requesterId, pagination, ct);
        return new PagedResult<ProjectDto>
        {
            Items = result.Items.Select(MapToDto),
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize
        };
    }

    public async Task<ProjectDto> CreateAsync(CreateProjectRequest request, Guid ownerId, CancellationToken ct = default)
    {
        var owner = await userRepo.GetByIdAsync(ownerId, ct)
            ?? throw new NotFoundException(nameof(User), ownerId);

        var project = new Project
        {
            Name = request.Name,
            Description = request.Description,
            Deadline = request.Deadline,
            OwnerId = ownerId
        };

        await projectRepo.CreateAsync(project, ct);

        // Owner is automatically a Lead member
        await projectRepo.AddMemberAsync(new ProjectMember
        {
            ProjectId = project.Id,
            UserId = ownerId,
            ProjectRole = ProjectRole.Lead
        }, ct);

        await auditRepo.LogAsync(new AuditLog
        {
            EntityName = nameof(Project),
            EntityId = project.Id,
            Action = AuditAction.Create,
            NewValues = $"{{\"name\":\"{project.Name}\",\"ownerId\":\"{ownerId}\"}}",
            PerformedById = ownerId
        }, ct);

        logger.LogInformation("Project '{Name}' created by {OwnerId}", project.Name, ownerId);

        // Reload with details
        project.Owner = owner;
        return MapToDto(project);
    }

    public async Task<ProjectDto> UpdateAsync(Guid id, UpdateProjectRequest request, Guid requesterId, CancellationToken ct = default)
    {
        var project = await projectRepo.GetByIdAsync(id, includeDetails: true, ct)
            ?? throw new NotFoundException(nameof(Project), id);

        if (project.OwnerId != requesterId)
            throw new ForbiddenException("Only the project owner can update this project.");

        var oldValues = $"{{\"name\":\"{project.Name}\",\"status\":\"{project.Status}\"}}";

        project.Name = request.Name;
        project.Description = request.Description;
        project.Deadline = request.Deadline;
        project.Status = request.Status;

        await projectRepo.UpdateAsync(project, ct);

        await auditRepo.LogAsync(new AuditLog
        {
            EntityName = nameof(Project),
            EntityId = project.Id,
            Action = AuditAction.Update,
            OldValues = oldValues,
            NewValues = $"{{\"name\":\"{project.Name}\",\"status\":\"{project.Status}\"}}",
            PerformedById = requesterId
        }, ct);

        return MapToDto(project);
    }

    public async Task DeleteAsync(Guid id, Guid requesterId, CancellationToken ct = default)
    {
        var project = await projectRepo.GetByIdAsync(id)
            ?? throw new NotFoundException(nameof(Project), id);

        if (project.OwnerId != requesterId)
            throw new ForbiddenException("Only the project owner can delete this project.");

        await projectRepo.DeleteAsync(project, ct);

        await auditRepo.LogAsync(new AuditLog
        {
            EntityName = nameof(Project),
            EntityId = project.Id,
            Action = AuditAction.Delete,
            OldValues = $"{{\"name\":\"{project.Name}\"}}",
            PerformedById = requesterId
        }, ct);

        logger.LogWarning("Project '{Name}' ({Id}) deleted by {RequesterId}", project.Name, id, requesterId);
    }

    public async Task AddMemberAsync(Guid projectId, AddMemberRequest request, Guid requesterId, CancellationToken ct = default)
    {
        var project = await projectRepo.GetByIdAsync(projectId)
            ?? throw new NotFoundException(nameof(Project), projectId);

        if (project.OwnerId != requesterId)
            throw new ForbiddenException("Only the project owner can add members.");

        var userToAdd = await userRepo.GetByIdAsync(request.UserId, ct)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        var existing = await projectRepo.GetMemberAsync(projectId, request.UserId, ct);
        if (existing != null)
            throw new ConflictException($"User '{userToAdd.Email}' is already a member of this project.");

        await projectRepo.AddMemberAsync(new ProjectMember
        {
            ProjectId = projectId,
            UserId = request.UserId,
            ProjectRole = request.ProjectRole
        }, ct);
    }

    public async Task RemoveMemberAsync(Guid projectId, Guid userId, Guid requesterId, CancellationToken ct = default)
    {
        var project = await projectRepo.GetByIdAsync(projectId)
            ?? throw new NotFoundException(nameof(Project), projectId);

        if (project.OwnerId != requesterId)
            throw new ForbiddenException("Only the project owner can remove members.");

        if (userId == project.OwnerId)
            throw new BadRequestException("Cannot remove the project owner from the project.");

        await projectRepo.RemoveMemberAsync(projectId, userId, ct);
    }

    private static ProjectDto MapToDto(Project p) => new(
        Id: p.Id,
        Name: p.Name,
        Description: p.Description,
        Status: p.Status.ToString(),
        Deadline: p.Deadline,
        CreatedAt: p.CreatedAt,
        Owner: p.Owner != null
            ? new UserDto(p.Owner.Id, p.Owner.FullName, p.Owner.Email, p.Owner.Role.ToString(), p.Owner.IsActive, p.Owner.CreatedAt, p.Owner.LastLoginAt)
            : new UserDto(p.OwnerId, "Unknown", "", "Unknown", false, DateTime.UtcNow, null),
        TaskCount: p.Tasks?.Count ?? 0,
        CompletedTaskCount: p.Tasks?.Count(t => t.Status == Entities.TaskStatus.Done) ?? 0
    );
}
