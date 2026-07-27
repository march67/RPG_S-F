namespace BackBase.Application.Commands.InviteGuildMember;

using BackBase.Application.Constants;
using BackBase.Domain.Constants;
using FluentValidation;

public sealed class InviteGuildMemberCommandValidator : AbstractValidator<InviteGuildMemberCommand>
{
    public InviteGuildMemberCommandValidator()
    {
        RuleFor(x => x.CallerUserId)
            .NotEmpty().WithMessage(GuildErrorMessages.UserIdRequired);

        RuleFor(x => x.GuildId)
            .NotEmpty().WithMessage(GuildErrorMessages.GuildIdRequired);

        RuleFor(x => x.Pseudo)
            .NotEmpty().WithMessage(GuildErrorMessages.PseudoRequired)
            .MinimumLength(CharacterConstants.MinNameLength).WithMessage(GuildErrorMessages.PseudoLengthInvalid)
            .MaximumLength(CharacterConstants.MaxNameLength).WithMessage(GuildErrorMessages.PseudoLengthInvalid);
    }
}
