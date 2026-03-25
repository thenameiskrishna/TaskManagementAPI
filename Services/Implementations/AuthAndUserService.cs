using System.Security.Claims;
using TaskManagementAPI.Common;
using TaskManagementAPI.DTOs;
using TaskManagementAPI.Entities;
using TaskManagementAPI.Helpers;
using TaskManagementAPI.Repositories.Interfaces;
using TaskManagementAPI.Services.Interfaces;

namespace TaskManagementAPI.Services.Implementations;

// ── Auth Service ──────────────────────────────────────────────────────────────

public class AuthService(
    IUserRepository userRepo,
    IAuditRepository auditRepo,
    JwtHelper jwtHelper,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (await userRepo.EmailExistsAsync(request.Email, ct))
            throw new ConflictException($"Email '{request.Email}' is already registered.");

        if (!PasswordHelper.IsStrongPassword(request.Password))
            throw new BadRequestException(
                "Password must be at least 8 characters with uppercase, lowercase, digit, and special character.");

        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email.ToLower(),
            PasswordHash = PasswordHelper.Hash(request.Password),
            Role = Role.Member
        };

        await userRepo.CreateAsync(user, ct);
        logger.LogInformation("New user registered: {Email}", user.Email);

        await auditRepo.LogAsync(new AuditLog
        {
            EntityName = nameof(User),
            EntityId = user.Id,
            Action = AuditAction.Create,
            PerformedById = user.Id,
            PerformedByEmail = user.Email,
            NewValues = $"{{\"email\":\"{user.Email}\",\"role\":\"{user.Role}\"}}"
        }, ct);

        return BuildAuthResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress = null, CancellationToken ct = default)
    {
        var user = await userRepo.GetByEmailAsync(request.Email, ct)
            ?? throw new UnauthorizedException("Invalid email or password.");

        if (!user.IsActive)
            throw new ForbiddenException("Your account has been deactivated. Contact an administrator.");

        if (!PasswordHelper.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid email or password.");

        user.LastLoginAt = DateTime.UtcNow;
        await userRepo.UpdateAsync(user, ct);

        await auditRepo.LogAsync(new AuditLog
        {
            EntityName = nameof(User),
            EntityId = user.Id,
            Action = AuditAction.Login,
            PerformedById = user.Id,
            PerformedByEmail = user.Email,
            IpAddress = ipAddress
        }, ct);

        logger.LogInformation("User logged in: {Email} from {Ip}", user.Email, ipAddress);
        return BuildAuthResponse(user);
    }

    private AuthResponse BuildAuthResponse(User user)
    {
        var accessToken = jwtHelper.GenerateAccessToken(user);
        var refreshToken = JwtHelper.GenerateRefreshToken();
        var expiresAt = DateTime.UtcNow.AddMinutes(60);

        return new AuthResponse(
            AccessToken: accessToken,
            RefreshToken: refreshToken,
            ExpiresAt: expiresAt,
            User: MapToDto(user)
        );
    }

    private static UserDto MapToDto(User u) =>
        new(u.Id, u.FullName, u.Email, u.Role.ToString(), u.IsActive, u.CreatedAt, u.LastLoginAt);
}

// ── User Service ──────────────────────────────────────────────────────────────

public class UserService(
    IUserRepository userRepo,
    IAuditRepository auditRepo,
    ILogger<UserService> logger) : IUserService
{
    public async Task<UserDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var user = await userRepo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(nameof(User), id);
        return MapToDto(user);
    }

    public async Task<PagedResult<UserDto>> GetAllAsync(PaginationParams pagination, CancellationToken ct = default)
    {
        var result = await userRepo.GetAllAsync(pagination, ct);
        return new PagedResult<UserDto>
        {
            Items = result.Items.Select(MapToDto),
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize
        };
    }

    public async Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest request, Guid requesterId, CancellationToken ct = default)
    {
        var user = await userRepo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(nameof(User), id);

        if (id != requesterId)
            throw new ForbiddenException("You can only update your own profile.");

        var oldName = user.FullName;
        user.FullName = request.FullName;
        await userRepo.UpdateAsync(user, ct);

        await auditRepo.LogAsync(new AuditLog
        {
            EntityName = nameof(User),
            EntityId = user.Id,
            Action = AuditAction.Update,
            OldValues = $"{{\"fullName\":\"{oldName}\"}}",
            NewValues = $"{{\"fullName\":\"{user.FullName}\"}}",
            ChangedFields = "FullName",
            PerformedById = requesterId
        }, ct);

        return MapToDto(user);
    }

    public async Task DeactivateAsync(Guid id, Guid requesterId, CancellationToken ct = default)
    {
        var user = await userRepo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(nameof(User), id);

        user.IsActive = false;
        await userRepo.UpdateAsync(user, ct);

        await auditRepo.LogAsync(new AuditLog
        {
            EntityName = nameof(User),
            EntityId = user.Id,
            Action = AuditAction.Update,
            ChangedFields = "IsActive",
            OldValues = "{\"isActive\":true}",
            NewValues = "{\"isActive\":false}",
            PerformedById = requesterId
        }, ct);

        logger.LogWarning("User {Id} deactivated by {RequesterId}", id, requesterId);
    }

    private static UserDto MapToDto(User u) =>
        new(u.Id, u.FullName, u.Email, u.Role.ToString(), u.IsActive, u.CreatedAt, u.LastLoginAt);
}
