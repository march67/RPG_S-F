using BackBase.Application.DTOs.Output;
using MediatR;

namespace BackBase.Application.Commands.SendChatMessage;

public record SendChatMessageCommand(
    Guid SenderUserId,
    string ChannelName,
    string Message) : IRequest<ChatMessageOutput>;
