using BackBase.Application.Constants;
using BackBase.Application.Exceptions;
using BackBase.Domain.Common;
using FluentValidation.Results;
using MediatR;

namespace BackBase.Application.Behaviors;

public sealed class DomainExceptionTranslationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        try
        {
            return await next().ConfigureAwait(false);
        }
        catch (InsufficientGoldDomainException ex)
        {
            throw new ConflictException(ex.Message);
        }
        catch (InsufficientEnergyDomainException ex)
        {
            throw new ConflictException(ex.Message);
        }
        catch (EquipmentConflictDomainException ex)
        {
            throw new ConflictException(ex.Message);
        }
        catch (GuildConflictDomainException ex)
        {
            throw new ConflictException(ex.Message);
        }
        catch (ForbiddenDomainException ex)
        {
            throw new ForbiddenException(ex.Message);
        }
        catch (DomainException ex)
        {
            throw new ValidationException(new[]
            {
                new ValidationFailure(ValidationErrorKeys.Domain, ex.Message),
            });
        }
    }
}
