using CommunityToolkit.Mvvm.Messaging;
using Microsoft.EntityFrameworkCore;
using Treadix.Application.Contracts;
using Treadix.Domain.Entities;
using Treadix.Domain.Events;
using Treadix.Infrastructure.Database;
using Treadix.Security;

namespace Treadix.Infrastructure.Services;

public sealed class AuthAndRbacService
{
    private readonly TreadixDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IMessenger _messenger;

    public AuthAndRbacService(TreadixDbContext db, IPasswordHasher hasher, IMessenger messenger)
    {
        _db = db;
        _hasher = hasher;
        _messenger = messenger;
    }

    public async Task<AuthResult> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            return new AuthResult(false, ErrorMessage: "Kullanıcı adı ve şifre zorunludur.");

        var normalized = username.Trim();
        var user = await _db.Users
            .Include(u => u.Role)
            .ThenInclude(r => r!.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Username == normalized, ct);

        if (user is null || !user.Active)
            return new AuthResult(false, ErrorMessage: "Kullanıcı adı veya şifre hatalı.");

        if (!_hasher.Verify(password, user.PasswordHash, user.PasswordSalt))
            return new AuthResult(false, ErrorMessage: "Kullanıcı adı veya şifre hatalı.");

        // Seamless transparent upgrade from legacy 10k PBKDF2 to modern 100k v2 hash
        if (_hasher.NeedsUpgrade(user.PasswordHash))
        {
            var (newHash, newSalt) = _hasher.HashPassword(password);
            user.PasswordHash = newHash;
            user.PasswordSalt = newSalt;
            user.UpdatedAt = DateTimeOffset.UtcNow;
        }

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Username = user.Username,
            Category = "Authentication",
            Action = "UserLoggedIn",
            Module = "Auth",
            AffectedTable = "users",
            AffectedId = user.Id
        });
        await _db.SaveChangesAsync(ct);

        var perms = user.Role?.RolePermissions
            .Where(rp => rp.Permission is not null)
            .Select(rp => rp.Permission!.Code)
            .ToHashSet(StringComparer.OrdinalIgnoreCase) ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var session = new UserSessionDto(user.Id, user.Username, user.FullName, user.Role?.Name ?? "User", perms);
        _messenger.Send(new UserLoggedInEvent(user.Id, user.Username, DateTimeOffset.UtcNow));
        return new AuthResult(true, session);
    }

    public async Task<User> CreateUserAsync(string username, string fullName, string email, string password, long roleId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(username)) throw new ArgumentException("Kullanıcı adı zorunludur.", nameof(username));
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6) throw new ArgumentException("Şifre en az 6 karakter olmalıdır.", nameof(password));

        var (hash, salt) = _hasher.HashPassword(password);
        var user = new User
        {
            Username = username.Trim(),
            FullName = fullName.Trim(),
            Email = email.Trim(),
            PasswordHash = hash,
            PasswordSalt = salt,
            RoleId = roleId,
            Active = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);
        return user;
    }

    public async Task<IReadOnlySet<long>> GetRolePermissionIdsAsync(long roleId, CancellationToken ct = default)
    {
        var ids = await _db.RolePermissions.AsNoTracking()
            .Where(rp => rp.RoleId == roleId)
            .Select(rp => rp.PermissionId)
            .ToListAsync(ct);
        return ids.ToHashSet();
    }

    /// <summary>
    /// Atomically replaces role permissions without wiping unrelated roles (fixes legacy C++ AdminHomePage bug).
    /// </summary>
    public async Task SaveRolePermissionsAsync(long roleId, IEnumerable<long> permissionIds, long actorUserId, CancellationToken ct = default)
    {
        var targetIds = permissionIds.Distinct().ToHashSet();
        var existing = await _db.RolePermissions.Where(rp => rp.RoleId == roleId).ToListAsync(ct);

        var toRemove = existing.Where(e => !targetIds.Contains(e.PermissionId)).ToList();
        var existingSet = existing.Select(e => e.PermissionId).ToHashSet();
        var toAdd = targetIds.Where(id => !existingSet.Contains(id)).Select(id => new RolePermission { RoleId = roleId, PermissionId = id }).ToList();

        _db.RolePermissions.RemoveRange(toRemove);
        _db.RolePermissions.AddRange(toAdd);

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = actorUserId,
            Username = $"user:{actorUserId}",
            Category = "Security",
            Action = "RolePermissionsUpdated",
            Module = "Admin",
            AffectedTable = "role_permissions",
            AffectedId = roleId,
            NewValuesJson = $"{{\"granted\":{toAdd.Count},\"revoked\":{toRemove.Count}}}"
        });

        await _db.SaveChangesAsync(ct);
    }

    public static bool HasPermission(UserSessionDto session, string requiredPermission) =>
        session.Permissions.Contains("Admin.*") || session.Permissions.Contains(requiredPermission);

    public async Task ResetPasswordAsync(long userId, string newPassword, long actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            throw new ArgumentException("Yeni şifre en az 6 karakter olmalıdır.", nameof(newPassword));

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new InvalidOperationException($"Kullanıcı #{userId} bulunamadı.");

        var (hash, salt) = _hasher.HashPassword(newPassword);
        user.PasswordHash = hash;
        user.PasswordSalt = salt;
        user.UpdatedAt = DateTimeOffset.UtcNow;

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = actorUserId,
            Username = $"user:{actorUserId}",
            Category = "Security",
            Action = "PasswordReset",
            Module = "Admin",
            AffectedTable = "users",
            AffectedId = userId
        });

        await _db.SaveChangesAsync(ct);
        _messenger.Send(new PasswordChangedEvent(userId, actorUserId, DateTimeOffset.UtcNow));
    }

    public async Task SetUserActiveStatusAsync(long userId, bool active, long actorUserId, CancellationToken ct = default)
    {
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new InvalidOperationException($"Kullanıcı #{userId} bulunamadı.");

        if (!active && string.Equals(user.Role?.Name, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            var otherActiveAdmins = await _db.Users
                .Include(u => u.Role)
                .CountAsync(u => u.Id != userId && u.Active && u.Role != null && u.Role.Name == "Admin", ct);
            if (otherActiveAdmins == 0)
                throw new InvalidOperationException("Sistemdeki son aktif yönetici hesabı pasife alınamaz.");
        }

        user.Active = active;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<Role> CreateRoleAsync(string name, string? description, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Rol adı zorunludur.", nameof(name));

        var role = new Role { Name = name.Trim(), Description = description?.Trim() };
        _db.Roles.Add(role);
        await _db.SaveChangesAsync(ct);
        return role;
    }

    public async Task<IReadOnlyList<User>> GetUsersAsync(CancellationToken ct = default) =>
        await _db.Users.AsNoTracking().Include(u => u.Role).OrderBy(u => u.Username).ToListAsync(ct);

    public async Task<IReadOnlyList<Role>> GetRolesAsync(CancellationToken ct = default) =>
        await _db.Roles.AsNoTracking().OrderBy(r => r.Name).ToListAsync(ct);

    public async Task<IReadOnlyList<Permission>> GetPermissionsAsync(CancellationToken ct = default) =>
        await _db.Permissions.AsNoTracking().OrderBy(p => p.Category).ThenBy(p => p.Code).ToListAsync(ct);

    public async Task<IReadOnlyList<AuditLog>> GetAuditLogsAsync(int take = 150, CancellationToken ct = default) =>
        await _db.AuditLogs.AsNoTracking().OrderByDescending(a => a.Timestamp).Take(take).ToListAsync(ct);

    public async Task ChangeOwnPasswordAsync(long userId, string currentPassword, string newPassword, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            throw new ArgumentException("Yeni şifre en az 6 karakter olmalıdır.", nameof(newPassword));

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new InvalidOperationException($"Kullanıcı #{userId} bulunamadı.");

        if (!_hasher.Verify(currentPassword, user.PasswordHash, user.PasswordSalt))
            throw new InvalidOperationException("Mevcut şifreniz hatalı.");

        await ResetPasswordAsync(userId, newPassword, userId, ct);
    }
}
