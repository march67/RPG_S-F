namespace BackBase.Application.Queries.GetCombatLogs;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class GetCombatLogsQueryValidator : AbstractValidator<GetCombatLogsQuery>
{
    public GetCombatLogsQueryValidator()
    {
        RuleFor(x => x.RequestingUserId)
            .NotEmpty()
            .WithMessage(CombatLogErrorMessages.UserIdRequired);

        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(PaginationConstants.DefaultPage)
            .WithMessage("Page must be greater than or equal to 1");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(PaginationConstants.MinPageSize, PaginationConstants.MaxPageSize)
            .WithMessage($"Page size must be between {PaginationConstants.MinPageSize} and {PaginationConstants.MaxPageSize}");
    }
}
