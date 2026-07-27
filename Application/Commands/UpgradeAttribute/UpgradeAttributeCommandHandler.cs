using BackBase.Application.Constants;
using BackBase.Application.DTOs.Output;
using BackBase.Application.Exceptions;
using BackBase.Domain.Common;
using BackBase.Domain.Interfaces;
using MediatR;

namespace BackBase.Application.Commands.UpgradeAttribute;

public sealed class UpgradeAttributeCommandHandler : IRequestHandler<UpgradeAttributeCommand, CharacterOutput>
{
    private readonly ICharacterRepository _repository;

    public UpgradeAttributeCommandHandler(ICharacterRepository repository)
    {
        _repository = repository;
    }

    public async Task<CharacterOutput> Handle(UpgradeAttributeCommand request, CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;

        var character = await _repository.GetByUserIdWithItemsAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(CharacterErrorMessages.CharacterNotFound);

        try
        {
            character.UpgradeAttribute(request.Stat);
        }
        catch (InsufficientGoldDomainException)
        {
            throw new ConflictException(CharacterErrorMessages.InsufficientGold);
        }

        await _repository.UpdateAsync(character, cancellationToken).ConfigureAwait(false);

        return CharacterOutput.FromEntity(character, utcNow);
    }
}
