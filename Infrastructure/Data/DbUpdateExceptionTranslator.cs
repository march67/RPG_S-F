namespace BackBase.Infrastructure.Data;

using BackBase.Application.Constants;
using BackBase.Application.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

internal static class DbUpdateExceptionTranslator
{
    private const string NormalizedNameIndex = "IX_Characters_NormalizedName";
    private const string UserIdIndex = "IX_Characters_UserId";
    private const string EquippedSlotIndex = "IX_Items_CharacterId_Slot";
    private const string GuildNormalizedNameIndex = "IX_Guilds_NormalizedName";
    private const string GuildMembershipUserIdIndex = "IX_GuildMemberships_UserId";

    public static async Task SaveChangesAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(CharacterErrorMessages.CharacterUpdateConflict);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException postgresException
                  && postgresException.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            var message = postgresException.ConstraintName switch
            {
                NormalizedNameIndex => CharacterErrorMessages.NameAlreadyTaken,
                UserIdIndex => CharacterErrorMessages.UserAlreadyHasCharacter,
                EquippedSlotIndex => ItemErrorMessages.SlotAlreadyOccupied,
                GuildNormalizedNameIndex => GuildErrorMessages.NameAlreadyTaken,
                GuildMembershipUserIdIndex => GuildErrorMessages.UserAlreadyInGuild,
                _ => CharacterErrorMessages.CharacterCreationConflict
            };
            throw new ConflictException(message);
        }
    }
}
