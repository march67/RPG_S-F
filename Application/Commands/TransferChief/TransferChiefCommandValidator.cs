namespace BackBase.Application.Commands.TransferChief;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class TransferChiefCommandValidator : AbstractValidator<TransferChiefCommand>
{
    public TransferChiefCommandValidator()
    {
        RuleFor(x => x.CallerUserId)
            .NotEmpty().WithMessage(GuildErrorMessages.UserIdRequired);

        RuleFor(x => x.GuildId)
            .NotEmpty().WithMessage(GuildErrorMessages.GuildIdRequired);

        RuleFor(x => x.NewChiefUserId)
            .NotEmpty().WithMessage(GuildErrorMessages.NewChiefUserIdRequired);
    }
}
