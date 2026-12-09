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
            .Select(u => new UserSummaryDto(u.Id, u.Email ?? string.Empty, u.FirstName, u.LastName))
            .ToDictionaryAsync(u => u.Id, cancellationToken);
    }

    public Task<ServiceResult<UserProfileViewModel>> GetProfileAsync(string userId, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<ServiceResult> UpdateProfileAsync(string userId, UserProfileViewModel model, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
}
