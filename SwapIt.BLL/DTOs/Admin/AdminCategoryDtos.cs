using System;

namespace SwapIt.BLL.DTOs.Admin
{
    public class AdminCategoryListItemDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int ListingsCount { get; set; }
        public bool CanDelete => ListingsCount == 0;
    }

    public class CreateCategoryDto
    {
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class UpdateCategoryDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
