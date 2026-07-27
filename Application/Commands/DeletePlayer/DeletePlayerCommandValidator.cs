namespace BackBase.Application.Commands.DeletePlayer;

using FluentValidation;

public sealed class DeletePlayerCommandValidator : AbstractValidator<DeletePlayerCommand>
{
    public DeletePlayerCommandValidator()
    {
        RuleFor(x => x.CallerUserId)
            .NotEmpty().WithMessage("Caller User ID is required");

        RuleFor(x => x.TargetUserId)
            .NotEmpty().WithMessage("Target User ID is required");
    }
}
