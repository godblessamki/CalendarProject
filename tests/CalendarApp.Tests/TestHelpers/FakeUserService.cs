namespace CalendarApp.Tests.TestHelpers;

using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

/// <summary>IUserService reading users straight from the test database (no UserManager needed).</summary>
public sealed class FakeUserService : IUserService
{
    private readonly ApplicationDbContext _context;

    public FakeUserService(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<string?> FindUserIdByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return _context.Users
            .Where(u => u.Email == email)
            .Select(u => (string?)u.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<int> CountUsersAsync(CancellationToken cancellationToken = default)
        => _context.Users.CountAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<string, UserSummaryDto>> GetUserSummariesAsync(IEnumerable<string> userIds, CancellationToken cancellationToken = default)
    {
        var ids = userIds.ToList();
        return await _context.Users
            .Where(u => ids.Contains(u.Id))
            .Select(u => new UserSummaryDto(u.Id, u.Email ?? string.Empty, u.FirstName, u.LastName, u.ProfileImagePath))
            .ToDictionaryAsync(u => u.Id, cancellationToken);
    }

    public async Task<ServiceResult<UserProfileViewModel>> GetProfileAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return user is null
            ? ServiceResult<UserProfileViewModel>.NotFound("Používateľ sa nenašiel.")
            : ServiceResult<UserProfileViewModel>.Success(new UserProfileViewModel
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                ProfileImagePath = user.ProfileImagePath,
                CreatedAt = user.CreatedAt
            });
    }

    public async Task<ServiceResult> UpdateProfileAsync(string userId, UserProfileViewModel model, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return ServiceResult.NotFound("Používateľ sa nenašiel.");
        }

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        await _context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetProfileImagePathAsync(string userId, string? path, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return ServiceResult.NotFound("Používateľ sa nenašiel.");
        }

        user.ProfileImagePath = path;
        await _context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }
}
