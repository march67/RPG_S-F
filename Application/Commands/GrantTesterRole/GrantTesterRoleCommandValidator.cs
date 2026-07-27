namespace BackBase.Application.Commands.GrantTesterRole;

using FluentValidation;

public sealed class GrantTesterRoleCommandValidator : AbstractValidator<GrantTesterRoleCommand>
{
    public GrantTesterRoleCommandValidator()
    {
        RuleFor(x => x.CallerUserId)
            .NotEmpty().WithMessage("Caller User ID is required");

        RuleFor(x => x.TargetUserId)
            .NotEmpty().WithMessage("Target User ID is required");
    }
}
