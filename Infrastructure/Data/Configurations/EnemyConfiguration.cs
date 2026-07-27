namespace BackBase.Infrastructure.Data.Configurations;

using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using BackBase.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class EnemyConfiguration : IEntityTypeConfiguration<Enemy>
{
    public void Configure(EntityTypeBuilder<Enemy> builder)
    {
        builder.ToTable("Enemies");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever();

        builder.Property(e => e.Name)
            .IsRequired()
            .HasMaxLength(EnemyConstants.MaxNameLength);

        builder.Property(e => e.Description)
            .HasMaxLength(EnemyConstants.MaxDescriptionLength);

        builder.Property(e => e.Class)
            .IsRequired();

        builder.Property(e => e.Level)
            .IsRequired();

        builder.Property(e => e.StrengthLevel)
            .IsRequired();

        builder.Property(e => e.AgilityLevel)
            .IsRequired();

        builder.Property(e => e.IntelligenceLevel)
            .IsRequired();

        builder.Property(e => e.CritChanceLevel)
            .IsRequired();

        builder.Property(e => e.Armor)
            .IsRequired();

        builder.HasData(
            new
            {
                Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"),
                Name = "Goblin Grunt",
                Description = (string?)"A scrawny goblin swinging a rusted blade.",
                Class = CharacterClass.Warrior,
                Level = 1,
                StrengthLevel = 1,
                AgilityLevel = 1,
                IntelligenceLevel = 1,
                CritChanceLevel = 1,
                Armor = 50
            },
            new
            {
                Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002"),
                Name = "Forest Sneak",
                Description = (string?)"A nimble bandit who strikes from the brush.",
                Class = CharacterClass.Ranger,
                Level = 2,
                StrengthLevel = 1,
                AgilityLevel = 2,
                IntelligenceLevel = 1,
                CritChanceLevel = 1,
                Armor = 30
            },
            new
            {
                Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003"),
                Name = "Novice Cultist",
                Description = (string?)"A novice spellcaster muttering ill omens.",
                Class = CharacterClass.Mage,
                Level = 3,
                StrengthLevel = 1,
                AgilityLevel = 1,
                IntelligenceLevel = 3,
                CritChanceLevel = 1,
                Armor = 10
            },
            new
            {
                Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000004"),
                Name = "Dire Wolf",
                Description = (string?)"A snarling beast with bone-crushing jaws.",
                Class = CharacterClass.Warrior,
                Level = 4,
                StrengthLevel = 4,
                AgilityLevel = 2,
                IntelligenceLevel = 1,
                CritChanceLevel = 1,
                Armor = 50
            },
            new
            {
                Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000005"),
                Name = "Bandit Marksman",
                Description = (string?)"A road-haunting archer with a steady aim.",
                Class = CharacterClass.Ranger,
                Level = 5,
                StrengthLevel = 2,
                AgilityLevel = 5,
                IntelligenceLevel = 1,
                CritChanceLevel = 2,
                Armor = 30
            },
            new
            {
                Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000006"),
                Name = "Frost Conjurer",
                Description = (string?)"An icy mage shrouded in winter mist.",
                Class = CharacterClass.Mage,
                Level = 6,
                StrengthLevel = 1,
                AgilityLevel = 2,
                IntelligenceLevel = 6,
                CritChanceLevel = 2,
                Armor = 10
            },
            new
            {
                Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000007"),
                Name = "Veteran Brigand",
                Description = (string?)"A battle-scarred raider with brutal swings.",
                Class = CharacterClass.Warrior,
                Level = 8,
                StrengthLevel = 8,
                AgilityLevel = 3,
                IntelligenceLevel = 1,
                CritChanceLevel = 2,
                Armor = 50
            },
            new
            {
                Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000008"),
                Name = "Arcane Adept",
                Description = (string?)"A masterful mage commanding raw arcane fury.",
                Class = CharacterClass.Mage,
                Level = 10,
                StrengthLevel = 2,
                AgilityLevel = 3,
                IntelligenceLevel = 10,
                CritChanceLevel = 3,
                Armor = 10
            });
    }
}
