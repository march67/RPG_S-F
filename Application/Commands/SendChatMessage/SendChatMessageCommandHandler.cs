using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Application.Interfaces;
using BackBase.Domain.Interfaces;
using MediatR;

namespace BackBase.Application.Commands.SendChatMessage;

public sealed class SendChatMessageCommandHandler : IRequestHandler<SendChatMessageCommand, ChatMessageOutput>
{
    private readonly IChatNotificationService _chatNotificationService;
    private readonly ICharacterRepository _characterRepository;

    public SendChatMessageCommandHandler(IChatNotificationService chatNotificationService, ICharacterRepository characterRepository)
    {
        _chatNotificationService = chatNotificationService;
        _characterRepository = characterRepository;
    }

    public async Task<ChatMessageOutput> Handle(SendChatMessageCommand request, CancellationToken cancellationToken)
    {
        var character = await _characterRepository
            .GetByUserIdAsync(request.SenderUserId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        var message = new ChatMessageOutput(    
            request.SenderUserId,
            character.Name,
            request.Message,
            DateTime.UtcNow);

        await _chatNotificationService.BroadcastToGroupAsync(
            request.ChannelName,
            message,
            cancellationToken).ConfigureAwait(false);

        return message;
    }
}
