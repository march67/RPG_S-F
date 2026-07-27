namespace BackBase.Application.Queries.GetTopLeaderboard;

using BackBase.Application.Constants;
using FluentValidation;

public sealed class GetTopLeaderboardQueryValidator : AbstractValidator<GetTopLeaderboardQuery>
{
    public GetTopLeaderboardQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(PaginationConstants.DefaultPage)
            .WithMessage("Page must be greater than or equal to 1");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(PaginationConstants.MinPageSize, PaginationConstants.MaxPageSize)
            .WithMessage($"Page size must be between {PaginationConstants.MinPageSize} and {PaginationConstants.MaxPageSize}");
    }
}
