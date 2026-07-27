namespace BackBase.Application.Commands.KickGuildMember;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class KickGuildMemberCommandValidator : AbstractValidator<KickGuildMemberCommand>
{
    public KickGuildMemberCommandValidator()
    {
        RuleFor(x => x.CallerUserId)
            .NotEmpty().WithMessage(GuildErrorMessages.UserIdRequired);

        RuleFor(x => x.GuildId)
            .NotEmpty().WithMessage(GuildErrorMessages.GuildIdRequired);

        RuleFor(x => x.TargetUserId)
            .NotEmpty().WithMessage(GuildErrorMessages.TargetUserIdRequired);
    }
}
