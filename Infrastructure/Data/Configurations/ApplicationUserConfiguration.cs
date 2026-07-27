namespace BackBase.Infrastructure.Data.Configurations;

using BackBase.Application.Constants;
using BackBase.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.AvatarUrl)
            .HasMaxLength(AccountConstants.AvatarUrlMaxLength);
    }
}
