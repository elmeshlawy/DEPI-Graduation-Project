using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SwapIt.BLL.DTOs.Address;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.PL.Extensions;
using SwapIt.PL.ViewModels;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Controllers
{
    [Authorize]
    public class AddressesController : BaseController
    {
        private readonly IAddressService _addressService;

        public AddressesController(IAddressService addressService)
        {
            _addressService = addressService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var res = await _addressService.ListAsync(CurrentUserId, ct);
            if (!res.IsSuccess)
            {
                return HandleFailure(res, "Index", "Home");
            }

            var addresses = (res.Data ?? Enumerable.Empty<AddressDto>())
                .Select(a => a.ToEntity())
                .ToList();

            return View(addresses);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new AddressFormViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Create(AddressFormViewModel model, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var dto = new AddressDto
            {
                Label = model.Label.Trim(),
                Governorate = model.Governorate.Trim(),
                City = model.City.Trim(),
                Street = model.Street.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                IsDefault = model.IsDefault
            };

            var res = await _addressService.CreateAsync(CurrentUserId, dto, ct);
            if (!res.IsSuccess)
            {
                AddErrors(res);
                return View(model);
            }

            TempData["Success"] = "Address added successfully.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
        {
            var res = await _addressService.GetAsync(id, CurrentUserId, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                return NotFound();
            }

            return View(res.Data.ToFormViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Guid id, AddressFormViewModel model, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var dto = new AddressDto
            {
                Id = id,
                Label = model.Label.Trim(),
                Governorate = model.Governorate.Trim(),
                City = model.City.Trim(),
                Street = model.Street.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                IsDefault = model.IsDefault
            };

            var res = await _addressService.UpdateAsync(CurrentUserId, id, dto, ct);
            if (!res.IsSuccess)
            {
                AddErrors(res);
                return View(model);
            }

            TempData["Success"] = "Address updated successfully.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> SetDefault(Guid id, CancellationToken ct)
        {
            var res = await _addressService.SetDefaultAsync(CurrentUserId, id, ct);
            return HandleResult(res, "Default address updated.", "Index");
        }

        [HttpPost]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            var res = await _addressService.DeleteAsync(CurrentUserId, id, ct);
            return HandleResult(res, "Address deleted successfully.", "Index");
        }
    }
}
