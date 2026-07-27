namespace BackBase.API.Mappings;

using BackBase.API.DTOs;
using BackBase.Application.DTOs.Output;

public static class AdminPlayerMapper
{
    public static AdminPlayerResponseDto ToAdminPlayerResponseDto(this AdminPlayerOutput output) =>
        new(output.UserId, output.Name, output.Level, output.RoleName);

    public static PagedResponseDto<AdminPlayerResponseDto> ToPagedResponseDto(this PagedResult<AdminPlayerOutput> result) =>
        new(
            result.Items.Select(item => item.ToAdminPlayerResponseDto()).ToList(),
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.HasNextPage);
}
