namespace BackBase.Application.Commands.RevokeTesterRole;

using FluentValidation;

public sealed class RevokeTesterRoleCommandValidator : AbstractValidator<RevokeTesterRoleCommand>
{
    public RevokeTesterRoleCommandValidator()
    {
        RuleFor(x => x.CallerUserId)
            .NotEmpty().WithMessage("Caller User ID is required");

        RuleFor(x => x.TargetUserId)
            .NotEmpty().WithMessage("Target User ID is required");
    }
}
