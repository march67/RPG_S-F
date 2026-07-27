namespace BackBase.Infrastructure.Data.Configurations;

using BackBase.Domain.Entities;
using BackBase.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class GuildMembershipConfiguration : IEntityTypeConfiguration<GuildMembership>
{
    public void Configure(EntityTypeBuilder<GuildMembership> builder)
    {
        builder.ToTable("GuildMemberships");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .ValueGeneratedNever();

        builder.Property(m => m.GuildId)
            .IsRequired();

        builder.Property(m => m.UserId)
            .IsRequired();

        builder.Property(m => m.Role)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(m => m.JoinedAt)
            .IsRequired();

        builder.HasIndex(m => m.UserId)
            .IsUnique()
            .HasDatabaseName("IX_GuildMemberships_UserId");

        builder.HasOne<Guild>()
            .WithMany(g => g.Memberships)
            .HasForeignKey(m => m.GuildId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
