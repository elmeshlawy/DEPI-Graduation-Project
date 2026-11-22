using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Admin;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.PL.Areas.Admin.Extensions;
using SwapIt.PL.ViewModels.Admin;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Areas.Admin.Controllers
{
    public class CategoriesController : AdminBaseController
    {
        private readonly IAdminCategoryService _adminCategoryService;
        private readonly ILogger<CategoriesController> _logger;

        public CategoriesController(
            IAdminCategoryService adminCategoryService,
            ILogger<CategoriesController> logger)
        {
            _adminCategoryService = adminCategoryService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct = default)
        {
            var result = await _adminCategoryService.GetAllAsync(CurrentUserId, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
                return View(new List<AdminCategoryListItemViewModel>());
            }

            var vm = result.Value.Select(c => c.ToViewModel()).ToList();
            return View(vm);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new AdminCategoryFormViewModel { IsActive = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminCategoryFormViewModel model, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            _logger.LogInformation("Admin {AdminId} creating category: {CategoryName}", CurrentUserId, model.Name);

            var dto = new CreateCategoryDto
            {
                Name = model.Name.Trim(),
                IsActive = model.IsActive
            };

            var result = await _adminCategoryService.CreateAsync(CurrentUserId, dto, ct);
            if (!result.IsSuccess)
            {
                AddErrors(result);
                return View(model);
            }

            TempData["Success"] = $"Category '{model.Name}' created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var result = await _adminCategoryService.GetByIdAsync(CurrentUserId, id, ct);
            if (!result.IsSuccess)
            {
                if (result.ErrorCode == ErrorCode.NotFound)
                {
                    return NotFound();
                }

                HandleFailure(result);
                return RedirectToAction(nameof(Index));
            }

            return View(result.Value.ToFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, AdminCategoryFormViewModel model, CancellationToken ct = default)
        {
            if (id == Guid.Empty || id != model.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            _logger.LogInformation("Admin {AdminId} updating category {CategoryId}: {CategoryName}", CurrentUserId, id, model.Name);

            var dto = new UpdateCategoryDto
            {
                Id = model.Id,
                Name = model.Name.Trim(),
                IsActive = model.IsActive
            };

            var result = await _adminCategoryService.UpdateAsync(CurrentUserId, dto, ct);
            if (!result.IsSuccess)
            {
                AddErrors(result);
                return View(model);
            }

            TempData["Success"] = $"Category '{model.Name}' updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            _logger.LogInformation("Admin {AdminId} toggling active state of category {CategoryId}", CurrentUserId, id);

            var result = await _adminCategoryService.ToggleActiveAsync(CurrentUserId, id, ct);
            if (!result.IsSuccess)
            {
                HandleFailure(result);
            }
            else
            {
                TempData["Success"] = "Category active status updated.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            _logger.LogInformation("Admin {AdminId} attempting to delete category {CategoryId}", CurrentUserId, id);

            var result = await _adminCategoryService.DeleteAsync(CurrentUserId, id, ct);
            if (!result.IsSuccess)
            {
                // Show the service's "has listings" error as a flash message
                TempData["Error"] = result.Message;
            }
            else
            {
                TempData["Success"] = "Category deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
