namespace BackBase.Infrastructure.Data.Configurations;

using System.Text.Json;
using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

public sealed class CombatLogConfiguration : IEntityTypeConfiguration<CombatLog>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<CombatLog> builder)
    {
        builder.ToTable("CombatLogs");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .ValueGeneratedNever();

        builder.Property(c => c.CharacterId)
            .IsRequired();

        builder.Property(c => c.CombatType)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(c => c.Outcome)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(c => c.OpponentName)
            .IsRequired()
            .HasMaxLength(CharacterConstants.MaxNameLength);

        builder.Property(c => c.MonsterId);

        builder.Property(c => c.OpponentCharacterId);

        builder.Property(c => c.TotalTurns)
            .IsRequired();

        builder.Property(c => c.ExperienceGained)
            .IsRequired();

        builder.Property(c => c.GoldGained)
            .IsRequired();

        builder.Property(c => c.CreatedAt)
            .IsRequired();

        var turnsConverter = new ValueConverter<IReadOnlyList<CombatTurn>, string>(
            turns => JsonSerializer.Serialize(turns, JsonOptions),
            json => JsonSerializer.Deserialize<List<CombatTurn>>(json, JsonOptions) ?? new List<CombatTurn>());

        var turnsComparer = new ValueComparer<IReadOnlyList<CombatTurn>>(
            (left, right) => left!.SequenceEqual(right!),
            turns => turns.Aggregate(0, (hash, turn) => HashCode.Combine(hash, turn.GetHashCode())),
            turns => turns.ToList());

        builder.Property(c => c.Turns)
            .HasColumnType("jsonb")
            .HasConversion(turnsConverter)
            .Metadata.SetValueComparer(turnsComparer);

        builder.HasOne<Character>()
            .WithMany()
            .HasForeignKey(c => c.CharacterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Character>()
            .WithMany()
            .HasForeignKey(c => c.OpponentCharacterId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(c => new { c.CharacterId, c.CreatedAt })
            .IsDescending(false, true);
    }
}
