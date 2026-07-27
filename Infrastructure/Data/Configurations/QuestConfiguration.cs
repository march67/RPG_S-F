namespace BackBase.Infrastructure.Data.Configurations;

using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class QuestConfiguration : IEntityTypeConfiguration<Quest>
{
    public void Configure(EntityTypeBuilder<Quest> builder)
    {
        builder.ToTable("Quests");

        builder.HasKey(q => q.Id);

        builder.Property(q => q.Id)
            .ValueGeneratedNever();

        builder.Property(q => q.CharacterId)
            .IsRequired();

        builder.HasIndex(q => q.CharacterId);

        builder.Property(q => q.Rank)
            .IsRequired();

        builder.Property(q => q.Cost)
            .IsRequired();

        builder.Property(q => q.Xp)
            .IsRequired();

        builder.Property(q => q.Gold)
            .IsRequired();

        builder.Property(q => q.Title)
            .IsRequired()
            .HasMaxLength(QuestFlavorConstants.TitleMaxLength);

        builder.Property(q => q.Description)
            .IsRequired()
            .HasMaxLength(QuestFlavorConstants.DescriptionMaxLength);

        builder.Property(q => q.AvailableAt);

        builder.OwnsOne(q => q.Enemy, enemy =>
        {
            enemy.Property(e => e.Name).HasColumnName("Enemy_Name").IsRequired();
            enemy.Property(e => e.Class).HasColumnName("Enemy_Class").IsRequired();
            enemy.Property(e => e.Level).HasColumnName("Enemy_Level").IsRequired();
            enemy.Property(e => e.StrengthLevel).HasColumnName("Enemy_StrengthLevel").IsRequired();
            enemy.Property(e => e.AgilityLevel).HasColumnName("Enemy_AgilityLevel").IsRequired();
            enemy.Property(e => e.IntelligenceLevel).HasColumnName("Enemy_IntelligenceLevel").IsRequired();
            enemy.Property(e => e.CritChanceLevel).HasColumnName("Enemy_CritChanceLevel").IsRequired();
            enemy.Property(e => e.Armor).HasColumnName("Enemy_Armor").IsRequired();
        });

        builder.Navigation(q => q.Enemy)
            .IsRequired();

        builder.HasOne<Character>()
            .WithMany(c => c.Quests)
            .HasForeignKey(q => q.CharacterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
