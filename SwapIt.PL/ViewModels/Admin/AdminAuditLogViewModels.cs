using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SwapIt.PL.ViewModels.Admin
{
    public class AdminAuditLogItemViewModel
    {
        public Guid Id { get; set; }
        public string AdminUserName { get; set; } = string.Empty;
        public string AdminEmail { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public string EntityId { get; set; } = string.Empty;
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
        public string? Reason { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class AdminAuditLogFilterViewModel
    {
        [Display(Name = "Search Action, Entity or Reason")]
        public string? Search { get; set; }

        [Display(Name = "Entity Type")]
        public string? EntityType { get; set; }

        [Display(Name = "Action")]
        public string? Action { get; set; }

        [Display(Name = "From Date")]
        [DataType(DataType.Date)]
        public DateTime? FromDate { get; set; }

        [Display(Name = "To Date")]
        [DataType(DataType.Date)]
        public DateTime? ToDate { get; set; }

        public int Page { get; set; } = 1;
    }

    public class AdminAuditLogIndexViewModel
    {
        public AdminAuditLogFilterViewModel Filter { get; set; } = new AdminAuditLogFilterViewModel();
        public IEnumerable<AdminAuditLogItemViewModel> Logs { get; set; } = new List<AdminAuditLogItemViewModel>();
        public List<string> EntityTypes { get; set; } = new List<string>();
        public List<string> Actions { get; set; } = new List<string>();
        public PaginationViewModel Pagination { get; set; } = new PaginationViewModel();
    }
}
