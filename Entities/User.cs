namespace TaskManagementAPI.Entities;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public Role Role { get; set; } = Role.Member;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }

    // Navigation
    public ICollection<Project> OwnedProjects { get; set; } = [];
    public ICollection<AppTask> AssignedTasks { get; set; } = [];
    public ICollection<ProjectMember> ProjectMemberships { get; set; } = [];
}

public enum Role
{
    Admin = 0,
    Manager = 1,
    Member = 2
}
