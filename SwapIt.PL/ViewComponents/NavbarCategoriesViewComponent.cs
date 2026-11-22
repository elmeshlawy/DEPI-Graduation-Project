using Microsoft.AspNetCore.Mvc;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using System.Linq;
using System.Threading.Tasks;

namespace SwapIt.PL.ViewComponents
{
    public class NavbarCategoriesViewComponent : ViewComponent
    {
        private readonly ICategoryService _categoryService;

        public NavbarCategoriesViewComponent(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var res = await _categoryService.GetActiveCategoriesAsync();
            var categories = (res.Data ?? Enumerable.Empty<BLL.DTOs.Category.CategoryDto>())
                .Select(c => new Category
                {
                    Id = c.Id,
                    Name = c.Name,
                    IsActive = true
                }).ToList();

            return View(categories);
        }
    }
}
