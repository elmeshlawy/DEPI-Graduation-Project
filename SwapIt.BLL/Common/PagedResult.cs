using System;
using System.Collections.Generic;

namespace SwapIt.BLL.Common
{
    public class PagedResult<T>
    {
        public IReadOnlyList<T> Items { get; set; } = new List<T>();
        public int TotalCount { get; set; }
        public int TotalItems => TotalCount;
        public int Page { get; set; } = 1;
        public int CurrentPage => Page;
        public int PageSize { get; set; } = 12;
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
        public bool HasPreviousPage => Page > 1;
        public bool HasNextPage => Page < TotalPages;
        public object? NormalizedFilter { get; set; }

        public PagedResult() { }

        public PagedResult(IReadOnlyList<T> items, int totalCount, int page, int pageSize, object? normalizedFilter = null)
        {
            Items = items;
            TotalCount = totalCount;
            Page = page < 1 ? 1 : page;
            PageSize = pageSize < 1 ? 12 : pageSize;
            NormalizedFilter = normalizedFilter;
        }
    }
}
