namespace BackBase.Infrastructure.Data.Configurations;

using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using BackBase.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class CharacterConfiguration : IEntityTypeConfiguration<Character>
{
    public void Configure(EntityTypeBuilder<Character> builder)
    {
        builder.ToTable("Characters");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.UserId)
            .IsRequired();

        builder.HasIndex(c => c.UserId)
            .IsUnique();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(CharacterConstants.MaxNameLength);

        builder.Property(c => c.NormalizedName)
            .IsRequired()
            .HasMaxLength(CharacterConstants.MaxNameLength);

        builder.HasIndex(c => c.NormalizedName)
            .IsUnique();

        builder.Property(c => c.Elo)
            .IsRequired()
            .HasDefaultValue(EloConstants.StartingRating);

        builder.HasIndex(c => new { c.Elo, c.Id })
            .HasDatabaseName("IX_Characters_Elo_Id");

        builder.Property(c => c.Energy)
            .IsRequired();

        builder.Property(c => c.EnergyUpdatedAt)
            .IsRequired();

        builder.Property(c => c.LastPvpCombatAt);

        builder.Property(c => c.RewardedPvpWinsToday)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(c => c.PvpWinsResetDay)
            .IsRequired()
            .HasColumnType("date");

        builder.Property(c => c.CreatedAt)
            .IsRequired();

        builder.Property(c => c.UpdatedAt)
            .IsRequired();

        builder.Navigation(c => c.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Navigation(c => c.Quests)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property<uint>("xmin")
            .IsRowVersion()
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate();
    }
}
