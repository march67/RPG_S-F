using BackBase.Application.Constants;
using BackBase.Application.Interfaces;
using BackBase.Domain.Enums;
using BackBase.Domain.Interfaces;

namespace BackBase.Infrastructure.Chat;

public sealed class ChannelAuthorizationService : IChannelAuthorizationService
{
    private readonly IGuildRepository _guildRepository;

    public ChannelAuthorizationService(IGuildRepository guildRepository)
    {
        _guildRepository = guildRepository;
    }

    public async Task<bool> CanUserAccessChannelAsync(Guid userId, ChannelType channelType, string channelId, CancellationToken cancellationToken = default)
    {
        switch (channelType)
        {
            case ChannelType.Global:
                return true;
            case ChannelType.Guild:
                // Guild channels use guildId.ToString("D") as their channelId.
                if (!Guid.TryParse(channelId, out var guildId))
                    return false;
                return await _guildRepository.IsUserInGuildAsync(userId, guildId, cancellationToken).ConfigureAwait(false);
            case ChannelType.DirectMessage:
            case ChannelType.Party:
                return false;
            default:
                throw new ArgumentOutOfRangeException(nameof(channelType), channelType, ChannelConstants.InvalidChannelType);
        }
    }
}
