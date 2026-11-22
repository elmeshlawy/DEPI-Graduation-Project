using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SwapIt.PL.ViewModels.Admin
{
    public class AdminCategoryListItemViewModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int ListingsCount { get; set; }
        public bool CanDelete => ListingsCount == 0;
    }

    public class AdminCategoryFormViewModel
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Category name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 100 characters.")]
        [Display(Name = "Category Name")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
