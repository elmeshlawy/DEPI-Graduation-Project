using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
    {
        public void Configure(EntityTypeBuilder<ApplicationUser> builder)
        {
            builder.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            builder.Property(u => u.AvatarPath).HasMaxLength(300);
            builder.Property(u => u.IsBlocked).HasDefaultValue(false);

            builder.Ignore(u => u.Address);
            builder.Ignore(u => u.Review);
        }
    }
}
