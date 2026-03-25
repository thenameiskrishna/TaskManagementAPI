namespace TaskManagementAPI.Entities;

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EntityName { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public AuditAction Action { get; set; }
    public string? OldValues { get; set; }  // JSON snapshot
    public string? NewValues { get; set; }  // JSON snapshot
    public string? ChangedFields { get; set; }
    public Guid? PerformedById { get; set; }
    public string? PerformedByEmail { get; set; }
    public string? IpAddress { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public enum AuditAction
{
    Create = 0,
    Update = 1,
    Delete = 2,
    StatusChange = 3,
    Login = 4,
    Logout = 5
}
