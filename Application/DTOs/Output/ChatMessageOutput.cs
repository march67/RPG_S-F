namespace BackBase.Application.DTOs.Output;

public record ChatMessageOutput(
    Guid SenderUserId,
    string SenderName,
    string Message,
    DateTime SentAt);
    