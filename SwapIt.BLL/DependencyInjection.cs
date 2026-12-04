using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SwapIt.BLL.Common.Options;
using SwapIt.BLL.Rules;
using SwapIt.BLL.Services.Implementations;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL;
using System;

namespace SwapIt.BLL
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddBusinessServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Register DAL dependencies
            services.AddDataAccess(configuration);

            // Upload Options
            services.Configure<UploadOptions>(options =>
            {
                var section = configuration.GetSection(UploadOptions.SectionName);
                options.RootPath = section["RootPath"] ?? string.Empty;
                options.RequestPath = section["RequestPath"] ?? string.Empty;
            });

            // Built-in Time Provider
            services.AddSingleton(TimeProvider.System);

            // Rules
            services.AddSingleton<IFeeCalculator, FeeCalculator>();
            services.AddSingleton<IOrderStateMachine, OrderStateMachine>();

            // Business Services
            services.AddScoped<IFeeService, FeeService>();
            services.AddScoped<IFileStorageService, FileStorageService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IAddressService, AddressService>();
            services.AddScoped<IUserProfileService, UserProfileService>();
            services.AddScoped<IListingService, ListingService>();
            services.AddScoped<IFavoriteService, FavoriteService>();
            services.AddScoped<IAuditService, AuditService>();
            services.AddScoped<IOrderLifecycleService, OrderLifecycleService>();
            services.AddScoped<ISaleOrderService, SaleOrderService>();
            services.AddScoped<ISwapService, SwapService>();
            services.AddScoped<ISwapOrderService, SwapOrderService>();
            services.AddScoped<IReviewService, ReviewService>();
            services.AddScoped<IReportService, ReportService>();
            services.AddScoped<IWalletService, WalletService>();
            services.AddScoped<IWalletService, WalletService>();

            // Admin Services (Phase 4)
            services.AddScoped<IAdminDashboardService, AdminDashboardService>();
            services.AddScoped<IAdminOrderService, AdminOrderService>();
            services.AddScoped<IAdminCategoryService, AdminCategoryService>();
            services.AddScoped<IAdminSettingsService, AdminSettingsService>();
            services.AddScoped<IAdminUserService, AdminUserService>();
            services.AddScoped<IAdminListingService, AdminListingService>();
            services.AddScoped<IAdminReportService, AdminReportService>();
            services.AddScoped<IAuditQueryService, AuditQueryService>();
            services.AddScoped<IRevenueReportService, RevenueReportService>();
            services.AddScoped<IExpiryService, ExpiryService>();

            return services;
        }

        // Backward-compatible overload
        public static IServiceCollection AddBusinessLogic(this IServiceCollection services, string connectionString)
        {
            services.AddDataAccess(connectionString);

            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IFeeCalculator, FeeCalculator>();
            services.AddSingleton<IOrderStateMachine, OrderStateMachine>();

            services.AddScoped<IFeeService, FeeService>();
            services.AddScoped<IFileStorageService, FileStorageService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IAddressService, AddressService>();
            services.AddScoped<IUserProfileService, UserProfileService>();
            services.AddScoped<IListingService, ListingService>();
            services.AddScoped<IFavoriteService, FavoriteService>();
            services.AddScoped<IAuditService, AuditService>();
            services.AddScoped<IOrderLifecycleService, OrderLifecycleService>();
            services.AddScoped<ISaleOrderService, SaleOrderService>();
            services.AddScoped<ISwapService, SwapService>();
            services.AddScoped<ISwapOrderService, SwapOrderService>();
            services.AddScoped<IReviewService, ReviewService>();
            services.AddScoped<IReportService, ReportService>();
            services.AddScoped<IWalletService, WalletService>();
            services.AddScoped<IWalletService, WalletService>();

            // Admin Services (Phase 4)
            services.AddScoped<IAdminDashboardService, AdminDashboardService>();
            services.AddScoped<IAdminOrderService, AdminOrderService>();
            services.AddScoped<IAdminCategoryService, AdminCategoryService>();
            services.AddScoped<IAdminSettingsService, AdminSettingsService>();
            services.AddScoped<IAdminUserService, AdminUserService>();
            services.AddScoped<IAdminListingService, AdminListingService>();
            services.AddScoped<IAdminReportService, AdminReportService>();
            services.AddScoped<IAuditQueryService, AuditQueryService>();
            services.AddScoped<IRevenueReportService, RevenueReportService>();
            services.AddScoped<IExpiryService, ExpiryService>();

            return services;
        }
    }
}
