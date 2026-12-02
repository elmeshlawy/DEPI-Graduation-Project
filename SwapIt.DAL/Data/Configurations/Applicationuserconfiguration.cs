using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for ApplicationUser.
    /// Sets column limits and ignores unmapped helper properties (Address, Review) used for backward compatibility.
    /// </summary>
    public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
    {
        public void Configure(EntityTypeBuilder<ApplicationUser> builder)
        {
            builder.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            builder.Property(u => u.AvatarPath).HasMaxLength(300);
            builder.Property(u => u.IsBlocked).HasDefaultValue(false);

            // Ignored from EF mapping: convenient in-memory accessors that compute from collections
            builder.Ignore(u => u.Address);
            builder.Ignore(u => u.Review);
        }
    }
}
