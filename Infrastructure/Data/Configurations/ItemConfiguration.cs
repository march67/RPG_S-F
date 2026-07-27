namespace BackBase.Infrastructure.Data.Configurations;

using BackBase.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("Items");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .ValueGeneratedNever();

        builder.Property(i => i.CharacterId)
            .IsRequired();

        builder.HasIndex(i => i.CharacterId);

        builder.Property(i => i.Class)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(i => i.Slot)
            .IsRequired();

        builder.Property(i => i.Rarity)
            .IsRequired();

        builder.Property(i => i.Level)
            .IsRequired();

        builder.Property(i => i.IsEquipped)
            .IsRequired()
            .HasDefaultValue(false);

        builder.OwnsOne(i => i.WeaponDamage, weaponDamage =>
        {
            weaponDamage.Property(w => w.Min).HasColumnName("WeaponDamageMin");
            weaponDamage.Property(w => w.Max).HasColumnName("WeaponDamageMax");
        });

        builder.OwnsMany(i => i.Stats, stats =>
        {
            stats.ToTable("ItemStatBonuses");
            stats.WithOwner().HasForeignKey("ItemId");
            stats.Property<int>("Id");
            stats.HasKey("Id");
            stats.Property(s => s.StatType).IsRequired();
            stats.Property(s => s.Value).IsRequired();
        });

        builder.Navigation(i => i.Stats)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne<Character>()
            .WithMany(c => c.Items)
            .HasForeignKey(i => i.CharacterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(i => new { i.CharacterId, i.Slot })
            .IsUnique()
            .HasFilter("\"IsEquipped\" = true");
    }
}
