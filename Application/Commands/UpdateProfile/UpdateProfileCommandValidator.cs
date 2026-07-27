namespace BackBase.Application.Commands.UpdateProfile;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class UpdateProfileCommandValidator : AbstractValidator<UpdateProfileCommand>
{
    public UpdateProfileCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(ValidationMessages.UserIdRequired);

        RuleFor(x => x.AvatarUrl)
            .MaximumLength(AccountConstants.AvatarUrlMaxLength)
            .WithMessage($"Avatar URL must not exceed {AccountConstants.AvatarUrlMaxLength} characters")
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out _))
            .When(x => !string.IsNullOrEmpty(x.AvatarUrl))
            .WithMessage("Avatar URL must be a valid URI");
    }
}
