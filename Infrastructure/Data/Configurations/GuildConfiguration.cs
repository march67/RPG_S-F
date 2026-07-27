namespace BackBase.Infrastructure.Data.Configurations;

using BackBase.Domain.Constants;
using BackBase.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class GuildConfiguration : IEntityTypeConfiguration<Guild>
{
    public void Configure(EntityTypeBuilder<Guild> builder)
    {
        builder.ToTable("Guilds");

        builder.HasKey(g => g.Id);

        builder.Property(g => g.Id)
            .ValueGeneratedNever();

        builder.Property(g => g.Name)
            .IsRequired()
            .HasMaxLength(GuildConstants.NameMaxLength);

        builder.Property(g => g.NormalizedName)
            .IsRequired()
            .HasMaxLength(GuildConstants.NameMaxLength);

        builder.HasIndex(g => g.NormalizedName)
            .IsUnique()
            .HasDatabaseName("IX_Guilds_NormalizedName");

        builder.Property(g => g.Description)
            .HasMaxLength(GuildConstants.DescriptionMaxLength);

        builder.Property(g => g.CreatedAt)
            .IsRequired();

        builder.Navigation(g => g.Memberships)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
