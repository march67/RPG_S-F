namespace BackBase.API.Mappings;

using BackBase.API.DTOs;
using BackBase.Application.DTOs.Output;

public static class LeaderboardMapper
{
    public static PagedResponseDto<LeaderboardTopEntryResponseDto> ToPagedResponseDto(this PagedResult<LeaderboardTopEntryOutput> result) =>
        new(
            result.Items
                .Select(item => new LeaderboardTopEntryResponseDto(
                    item.Rank,
                    item.CharacterId,
                    item.Name,
                    item.Level,
                    item.Elo))
                .ToList(),
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.HasNextPage);
}
