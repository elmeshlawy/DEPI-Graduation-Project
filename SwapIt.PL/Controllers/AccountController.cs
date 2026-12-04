using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SwapIt.DAL.Data;
using SwapIt.PL.Services;
using Microsoft.Extensions.Logging;
using SwapIt.BLL.DTOs.User;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL.Models;
using SwapIt.PL.Extensions;
using SwapIt.PL.ViewModels;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.PL.Controllers
{
    public class AccountController : BaseController
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IUserProfileService _userProfileService;
        private readonly AppDbContext _db;
        private readonly PasswordResetMailer _mailer;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IUserProfileService userProfileService,
            AppDbContext db,
            PasswordResetMailer mailer,
            ILogger<AccountController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _userProfileService = userProfileService;
            _db = db;
            _mailer = mailer;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new RegisterViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var existingUser = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "An account with this email address already exists.");
                return View(model);
            }

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                FullName = model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            await using var transaction = await _db.Database.BeginTransactionAsync();
            var createResult = await _userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var err in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, err.Description);
                }
                return View(model);
            }

            // Always assign role User (never Admin)
            var roleResult = await _userManager.AddToRoleAsync(user, "User");
            if (!roleResult.Succeeded)
            {
                _logger.LogError("Failed to assign role 'User' to newly registered user {UserId}", user.Id);
                ModelState.AddModelError(string.Empty, "Registration could not be completed. Please try again.");
                return View(model);
            }

            var nowUtc = DateTime.UtcNow;
            _db.Wallets.Add(new Wallet
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Balance = 0m,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            });
            await _db.SaveChangesAsync();

            await transaction.CommitAsync();
            _logger.LogInformation("New user registered successfully: {UserId} ({Email})", user.Id, user.Email);

            await _signInManager.SignInAsync(user, isPersistent: false);
            TempData["Success"] = "Welcome to SwapIt! Your account has been created successfully.";
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null, bool? blocked = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            if (blocked == true)
            {
                ViewBag.IsBlocked = true;
            }

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user == null)
            {
                _logger.LogWarning("Failed login attempt for non-existent email: {Email}", model.Email);
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(model);
            }

            if (await _userManager.IsLockedOutAsync(user))
            {
                ViewBag.IsLockedOut = true;
                _logger.LogWarning("Login attempt for locked-out user {UserId} ({Email})", user.Id, user.Email);
                return View(model);
            }

            if (user.IsBlocked)
            {
                ViewBag.IsBlocked = true;
                _logger.LogWarning("Blocked user attempted login: {UserId} ({Email})", user.Id, user.Email);
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                ViewBag.IsLockedOut = true;
                _logger.LogWarning("User account locked out after failed attempt: {UserId} ({Email})", user.Id, user.Email);
                return View(model);
            }

            if (result.Succeeded)
            {
                _logger.LogInformation("User logged in: {UserId} ({Email})", user.Id, user.Email);

                // Admin accounts redirected to Admin area
                if (await _userManager.IsInRoleAsync(user, "Admin"))
                {
                    return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
                }

                return SafeLocalRedirect(model.ReturnUrl);
            }

            _logger.LogWarning("Invalid password entered for user: {Email}", model.Email);
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            TempData["Success"] = "You have been logged out successfully.";
            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile(CancellationToken ct)
        {
            var res = await _userProfileService.GetMyProfileAsync(CurrentUserId, ct);
            if (!res.IsSuccess || res.Data == null)
            {
                return NotFound();
            }

            var model = new ProfileViewModel
            {
                FullName = res.Data.FullName,
                Email = res.Data.Email,
                PhoneNumber = res.Data.PhoneNumber,
                AvatarPath = res.Data.AvatarPath,
                Governorate = res.Data.Governorate
            };

            return View(model);
        }

        [Authorize]
        [HttpPost]
        [RequestSizeLimit(5 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 5 * 1024 * 1024)]
        public async Task<IActionResult> Profile(ProfileViewModel model, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var updateDto = new UpdateProfileDto
            {
                FullName = model.FullName,
                PhoneNumber = model.PhoneNumber,
                AvatarFile = model.AvatarFile?.ToDto()
            };

            var updateRes = await _userProfileService.UpdateProfileAsync(CurrentUserId, updateDto, ct);
            if (!updateRes.IsSuccess)
            {
                AddErrors(updateRes);
                return View(model);
            }

            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction("Profile");
        }

        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var err in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, err.Description);
                }
                return View(model);
            }

            // Invalidate other active sessions and refresh current session
            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = "Your password has been changed successfully.";
            return RedirectToAction("Profile");
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (!_mailer.IsConfigured)
            {
                ModelState.AddModelError(string.Empty, "Password recovery is currently unavailable. Please contact support.");
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user?.Email != null)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var path = Url.Action(nameof(ResetPassword), "Account", new { token, email = user.Email });
                if (path != null)
                    await _mailer.SendAsync(user.Email, path);
            }

            TempData["Success"] = "If this account exists, check your inbox for password reset instructions.";
            return View(model);
        }

        [HttpGet]
        public IActionResult ResetPassword(string? token = null, string? email = null)
        {
            if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(email))
            {
                return BadRequest("A valid password reset token and email are required.");
            }

            return View(new ResetPasswordViewModel
            {
                Token = token,
                Email = email
            });
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user == null)
            {
                // To prevent enumeration, redirect with success message
                TempData["Success"] = "Password has been reset successfully. You can now log in.";
                return RedirectToAction("Login");
            }

            var result = await _userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var err in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, err.Description);
                }
                return View(model);
            }

            TempData["Success"] = "Password has been reset successfully. You can now log in.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult AccessDenied(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View("~/Views/Shared/AccessDenied.cshtml");
        }
    }
}
