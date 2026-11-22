using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SwapIt.DAL.Models;
using System.Threading.Tasks;

namespace SwapIt.PL.Middleware
{
    public class BlockedUserMiddleware
    {
        private readonly RequestDelegate _next;

        public BlockedUserMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var userManager = context.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
                var user = await userManager.GetUserAsync(context.User);

                if (user != null && user.IsBlocked)
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<BlockedUserMiddleware>>();
                    logger.LogWarning("Blocked user {UserId} ({Email}) attempted to access {Path}. Forcing sign-out.",
                        user.Id, user.Email, context.Request.Path);

                    var signInManager = context.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>();
                    await signInManager.SignOutAsync();

                    context.Response.Redirect("/Account/Login?blocked=true");
                    return;
                }
            }

            await _next(context);
        }
    }
}
