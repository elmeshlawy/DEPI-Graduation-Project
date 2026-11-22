using Microsoft.AspNetCore.Mvc;
using SwapIt.BLL.Common;
using SwapIt.PL.Extensions;
using System;
using System.Linq;

namespace SwapIt.PL.Controllers
{
    public abstract class BaseController : Controller
    {
        protected Guid CurrentUserId => User.GetUserId();

        protected void AddErrors(Result result)
        {
            if (result.Errors != null)
            {
                foreach (var (key, errors) in result.Errors)
                {
                    foreach (var err in errors)
                    {
                        ModelState.AddModelError(key, err);
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(result.Message))
            {
                if (!ModelState.ContainsKey(string.Empty) || !ModelState[string.Empty]!.Errors.Any())
                {
                    ModelState.AddModelError(string.Empty, result.Message);
                }
            }
        }

        protected void HandleFailure(Result result)
        {
            TempData["Error"] = result.Message;
        }

        protected IActionResult HandleResult(Result result, string successMessage, Func<IActionResult> onSuccess, Func<IActionResult>? onFailure = null)
        {
            if (result.IsSuccess)
            {
                TempData["Success"] = successMessage;
                return onSuccess();
            }

            TempData["Error"] = result.Message;
            return onFailure != null ? onFailure() : onSuccess();
        }

        protected IActionResult HandleResult(Result result, string successMessage, string actionName, object? routeValues = null)
        {
            if (result.IsSuccess)
            {
                TempData["Success"] = successMessage;
                return routeValues != null ? RedirectToAction(actionName, routeValues) : RedirectToAction(actionName);
            }

            return HandleFailure(result, actionName, routeValues);
        }

        protected IActionResult HandleFailure(Result result, string fallbackAction, object? routeValues = null)
        {
            switch (result.ErrorCode)
            {
                case ErrorCode.NotFound:
                    return NotFound();

                case ErrorCode.Forbidden:
                    return Forbid();

                case ErrorCode.Unauthorized:
                    return Challenge();

                case ErrorCode.ValidationError:
                case ErrorCode.InvalidOperation:
                case ErrorCode.Conflict:
                default:
                    TempData["Error"] = result.Message;
                    return routeValues != null ? RedirectToAction(fallbackAction, routeValues) : RedirectToAction(fallbackAction);
            }
        }

        protected IActionResult HandleFailure(Result result, string fallbackAction, string fallbackController, object? routeValues = null)
        {
            switch (result.ErrorCode)
            {
                case ErrorCode.NotFound:
                    return NotFound();

                case ErrorCode.Forbidden:
                    return Forbid();

                case ErrorCode.Unauthorized:
                    return Challenge();

                case ErrorCode.ValidationError:
                case ErrorCode.InvalidOperation:
                case ErrorCode.Conflict:
                default:
                    TempData["Error"] = result.Message;
                    return routeValues != null 
                        ? RedirectToAction(fallbackAction, fallbackController, routeValues) 
                        : RedirectToAction(fallbackAction, fallbackController);
            }
        }

        protected IActionResult SafeLocalRedirect(string? returnUrl, string fallbackAction = "Index", string fallbackController = "Home")
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(fallbackAction, fallbackController);
        }
    }
}
