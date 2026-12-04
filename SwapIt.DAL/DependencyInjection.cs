using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SwapIt.DAL.Data;
using SwapIt.DAL.Models;
using SwapIt.DAL.Repositories.Implementations;
using SwapIt.DAL.Repositories.Interfaces;
using System;
using System.IO;

namespace SwapIt.DAL
{
    /// <summary>
    /// Service registration extensions for the Data Access Layer (SwapIt.DAL).
    /// Registers AppDbContext, ASP.NET Core Identity stores, repositories, UnitOfWork, and DbSeeder.
    /// </summary>
    public static class DependencyInjection
    {
        /// <summary>
        /// Registers data access services reading connection strings from IConfiguration.
        /// </summary>
        public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
        {
            var rawConnectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Server=.\\SQLEXPRESS;Database=SwapItDb;AttachDbFilename=|DataDirectory|\\SwapItDb.mdf;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

            var connectionString = ResolveConnectionString(rawConnectionString);

            return services.AddDataAccess(connectionString);
        }

        /// <summary>
        /// Registers DbContext, Identity stores, repositories, and UnitOfWork using the specified connection string.
        /// </summary>
        public static IServiceCollection AddDataAccess(this IServiceCollection services, string connectionString)
        {
            var resolvedConnectionString = ResolveConnectionString(connectionString);

            // Register AppDbContext with SQL Server provider
            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlServer(resolvedConnectionString);
            });

            // Identity stores registration for DAL models (ApplicationUser and IdentityRole<Guid>)
            services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>();

            // Scoped Repositories: one repository instance per HTTP request scope
            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            services.AddScoped<IListingRepository, ListingRepository>();
            services.AddScoped<IOrderRepository, OrderRepository>();
            services.AddScoped<ISwapOrderRepository, SwapOrderRepository>();
            services.AddScoped<ISwapProposalRepository, SwapProposalRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IAddressRepository, AddressRepository>();
            services.AddScoped<IFavoriteRepository, FavoriteRepository>();
            services.AddScoped<IReviewRepository, ReviewRepository>();
            services.AddScoped<IAuditLogRepository, AuditLogRepository>();
            services.AddScoped<ISettingsRepository, SettingsRepository>();
            services.AddScoped<ICategoryRepository, CategoryRepository>();
            services.AddScoped<IWalletRepository, WalletRepository>();

            // Scoped Unit of Work: coordinates repository transactions per HTTP request
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            // Database Seeder
            services.AddScoped<DbSeeder>();

            return services;
        }

        public static string ResolveConnectionString(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return connectionString;
            }

            var dataDirectory = ResolveDataDirectory();
            if (connectionString.Contains("|DataDirectory|", StringComparison.OrdinalIgnoreCase))
            {
                connectionString = connectionString.Replace("|DataDirectory|", dataDirectory, StringComparison.OrdinalIgnoreCase);
            }

            return connectionString;
        }

        public static string ResolveDataDirectory()
        {
            if (AppDomain.CurrentDomain.GetData("DataDirectory") is string existing && Directory.Exists(existing))
            {
                return existing;
            }

            var probeRoots = new[]
            {
                AppContext.BaseDirectory,
                Directory.GetCurrentDirectory()
            };

            foreach (var probeRoot in probeRoots)
            {
                if (string.IsNullOrWhiteSpace(probeRoot))
                {
                    continue;
                }

                var dir = new DirectoryInfo(probeRoot);
                while (dir != null)
                {
                    var candidateDbDir = Path.Combine(dir.FullName, "Database");
                    if (Directory.Exists(candidateDbDir) &&
                        (File.Exists(Path.Combine(dir.FullName, "SwapIt.sln")) ||
                         File.Exists(Path.Combine(candidateDbDir, "SwapItDb.mdf"))))
                    {
                        var resolvedPath = Path.GetFullPath(candidateDbDir);
                        AppDomain.CurrentDomain.SetData("DataDirectory", resolvedPath);
                        return resolvedPath;
                    }
                    dir = dir.Parent;
                }
            }

            var fallback = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "Database"));
            AppDomain.CurrentDomain.SetData("DataDirectory", fallback);
            return fallback;
        }
    }
}
