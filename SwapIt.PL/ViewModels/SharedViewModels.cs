using System.Collections.Generic;

namespace SwapIt.PL.ViewModels
{
    public class PaginationViewModel
    {
        public int CurrentPage { get; set; } = 1;
        public int Page { get => CurrentPage; set => CurrentPage = value; }
        public int TotalPages { get; set; } = 1;
        public int TotalItems { get; set; }
        public int PageSize { get; set; } = 12;
        public string Action { get; set; } = "Index";
        public string Controller { get; set; } = "Listings";
        public Dictionary<string, string> RouteValues { get; set; } = new Dictionary<string, string>();

        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;
    }

    public class EmptyStateViewModel
    {
        public string Icon { get; set; } = "bi-inbox";
        public string Title { get; set; } = "No items found";
        public string Message { get; set; } = "There are no records to display at this moment.";
        public string? ActionText { get; set; }
        public string? ActionUrl { get; set; }
        public string? ActionController { get; set; }
        public string? ActionAction { get; set; }
    }

    public class ConfirmModalViewModel
    {
        public string ModalId { get; set; } = "confirmModal";
        public string Title { get; set; } = "Confirm Action";
        public string Message { get; set; } = "Are you sure you want to proceed with this action?";
        public string ActionName { get; set; } = "";
        public string ControllerName { get; set; } = "";
        public string? RouteId { get; set; }
        public string ConfirmButtonText { get; set; } = "Confirm";
        public string ConfirmButtonClass { get; set; } = "btn-danger";
        public string Method { get; set; } = "POST";
    }
}
