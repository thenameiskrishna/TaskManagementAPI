using Microsoft.EntityFrameworkCore;
using TaskManagementAPI.Entities;
using TaskStatus = TaskManagementAPI.Entities.TaskStatus;

namespace TaskManagementAPI.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<AppTask> Tasks => Set<AppTask>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ── User ─────────────────────────────────────────────
        builder.Entity<User>(e =>
        {
            e.HasKey(u => u.Id);
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Email).HasMaxLength(256).IsRequired();
            e.Property(u => u.FullName).HasMaxLength(120).IsRequired();
            e.Property(u => u.Role).HasConversion<string>();
        });

        // ── Project ───────────────────────────────────────────
        builder.Entity<Project>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(200).IsRequired();
            e.Property(p => p.Status).HasConversion<string>();

            e.HasOne(p => p.Owner)
             .WithMany(u => u.OwnedProjects)
             .HasForeignKey(p => p.OwnerId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── ProjectMember (composite PK) ──────────────────────
        builder.Entity<ProjectMember>(e =>
        {
            e.HasKey(pm => new { pm.ProjectId, pm.UserId });
            e.Property(pm => pm.ProjectRole).HasConversion<string>();

            e.HasOne(pm => pm.Project)
             .WithMany(p => p.Members)
             .HasForeignKey(pm => pm.ProjectId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(pm => pm.User)
             .WithMany(u => u.ProjectMemberships)
             .HasForeignKey(pm => pm.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── AppTask ───────────────────────────────────────────
        builder.Entity<AppTask>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Title).HasMaxLength(300).IsRequired();
            e.Property(t => t.Status).HasConversion<string>();
            e.Property(t => t.Priority).HasConversion<string>();

            // Indexes for common query patterns
            e.HasIndex(t => t.Status);
            e.HasIndex(t => t.Priority);
            e.HasIndex(t => t.AssigneeId);
            e.HasIndex(t => new { t.ProjectId, t.Status });

            e.HasOne(t => t.Project)
             .WithMany(p => p.Tasks)
             .HasForeignKey(t => t.ProjectId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(t => t.Assignee)
             .WithMany(u => u.AssignedTasks)
             .HasForeignKey(t => t.AssigneeId)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(t => t.CreatedBy)
             .WithMany()
             .HasForeignKey(t => t.CreatedById)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── AuditLog ──────────────────────────────────────────
        builder.Entity<AuditLog>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.Action).HasConversion<string>();
            e.HasIndex(a => a.EntityId);
            e.HasIndex(a => a.Timestamp);
            e.HasIndex(a => a.PerformedById);
        });

        SeedData(builder);
    }

    private static void SeedData(ModelBuilder builder)
    {
        var adminId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var managerId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var projectId = Guid.Parse("00000000-0000-0000-0000-000000000010");

        builder.Entity<User>().HasData(
            new User
            {
                Id = adminId,
                FullName = "Admin User",
                Email = "admin@taskapi.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                Role = Role.Admin,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new User
            {
                Id = managerId,
                FullName = "Jane Manager",
                Email = "manager@taskapi.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Manager@123"),
                Role = Role.Manager,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        builder.Entity<Project>().HasData(new Project
        {
            Id = projectId,
            Name = "Sample Project",
            Description = "A demo project pre-seeded for testing",
            Status = ProjectStatus.Active,
            OwnerId = adminId,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });

        builder.Entity<AppTask>().HasData(
            new AppTask
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000020"),
                Title = "Set up CI/CD pipeline",
                Description = "Configure GitHub Actions for automated builds",
                Status = TaskStatus.InProgress,
                Priority = TaskPriority.High,
                ProjectId = projectId,
                AssigneeId = managerId,
                CreatedById = adminId,
                CreatedAt = new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc)
            },
            new AppTask
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000021"),
                Title = "Write API documentation",
                Description = "Document all endpoints using Swagger annotations",
                Status = TaskStatus.Todo,
                Priority = TaskPriority.Medium,
                ProjectId = projectId,
                CreatedById = adminId,
                CreatedAt = new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc)
            }
        );
    }
}
