namespace BackBase.Application.Commands.LeaveGuild;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class LeaveGuildCommandValidator : AbstractValidator<LeaveGuildCommand>
{
    public LeaveGuildCommandValidator()
    {
        RuleFor(x => x.CallerUserId)
            .NotEmpty().WithMessage(GuildErrorMessages.UserIdRequired);

        RuleFor(x => x.GuildId)
            .NotEmpty().WithMessage(GuildErrorMessages.GuildIdRequired);
    }
}
