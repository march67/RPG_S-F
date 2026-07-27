namespace BackBase.Infrastructure.Repositories;

using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Interfaces;
using BackBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public sealed class AdminPlayerReadRepository : IAdminPlayerReadRepository
{
    private readonly AppDbContext _dbContext;

    public AdminPlayerReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<AdminPlayerOutput>> GetPlayersAsync(
        int page,
        int pageSize,
        string? normalizedSearch,
        CancellationToken cancellationToken = default)
    {
        var query =
            from user in _dbContext.Users
            join character in _dbContext.Characters
                on user.Id equals character.UserId into characterGroup
            from character in characterGroup.DefaultIfEmpty()
            join userRole in _dbContext.UserRoles
                on user.Id equals userRole.UserId into userRoleGroup
            from userRole in userRoleGroup.DefaultIfEmpty()
            join role in _dbContext.Roles
                on userRole.RoleId equals role.Id into roleGroup
            from role in roleGroup.DefaultIfEmpty()
            select new
            {
                UserId = user.Id,
                Name = character != null ? character.Name : null,
                NormalizedName = character != null ? character.NormalizedName : null,
                Level = character != null ? (int?)character.Level : null,
                RoleName = role != null ? role.Name : null
            };

        if (normalizedSearch is not null)
            query = query.Where(p => p.NormalizedName != null && p.NormalizedName.Contains(normalizedSearch));

        var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

        var rows = await query
            .OrderBy(p => p.NormalizedName == null)
            .ThenBy(p => p.NormalizedName)
            .ThenBy(p => p.UserId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new AdminPlayerOutput(
                p.UserId,
                p.Name,
                p.Level,
                p.RoleName ?? AppRoles.Member))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new PagedResult<AdminPlayerOutput>(rows, page, pageSize, totalCount);
    }
}
