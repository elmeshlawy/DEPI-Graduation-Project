using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SwapIt.PL.Controllers;
using System;

namespace SwapIt.PL.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public abstract class AdminBaseController : BaseController
    {
        protected IActionResult RedirectToLocalOrFallback(string? returnUrl, string fallbackAction, object? routeValues = null)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return routeValues != null ? RedirectToAction(fallbackAction, routeValues) : RedirectToAction(fallbackAction);
        }
    }
}
