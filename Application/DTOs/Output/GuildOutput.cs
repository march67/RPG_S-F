using BackBase.Domain.Entities;

namespace BackBase.Application.DTOs.Output;

public sealed record GuildOutput(
    Guid Id,
    string Name,
    string? Description,
    DateTime CreatedAt,
    IReadOnlyList<GuildMemberOutput> Members)
{
    public static GuildOutput FromEntity(Guild guild)
    {
        var members = guild.Memberships
            .OrderByDescending(m => m.Role)
            .ThenBy(m => m.JoinedAt)
            .Select(GuildMemberOutput.FromEntity)
            .ToList();

        return new GuildOutput(guild.Id, guild.Name, guild.Description, guild.CreatedAt, members);
    }
}
