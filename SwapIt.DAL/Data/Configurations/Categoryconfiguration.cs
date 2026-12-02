using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SwapIt.DAL.Models;

namespace SwapIt.DAL.Data.Configurations
{
    /// <summary>
    /// Entity configuration for Category.
    /// Enforces uniqueness on Category Name to prevent duplicate categories in dropdowns and filters.
    /// </summary>
    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.HasKey(c => c.Id);

            builder.Property(c => c.Name).IsRequired().HasMaxLength(60);
            // Unique index prevents duplicate category names
            builder.HasIndex(c => c.Name).IsUnique();

            builder.Property(c => c.IsActive).HasDefaultValue(true);
        }
    }
}
