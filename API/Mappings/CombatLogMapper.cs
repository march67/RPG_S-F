namespace BackBase.API.Mappings;

using BackBase.API.DTOs;
using BackBase.Application.DTOs.Output;

public static class CombatLogMapper
{
    public static PagedResponseDto<CombatLogResponseDto> ToPagedResponseDto(this PagedResult<CombatLogListItemOutput> result) =>
        new(
            result.Items.Select(CombatLogResponseDto.FromOutput).ToList(),
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.HasNextPage);
}
