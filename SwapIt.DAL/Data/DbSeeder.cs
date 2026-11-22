using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SwapIt.DAL.Models;
using SwapIt.DAL.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SwapIt.DAL.Data
{
    public class DbSeeder
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole<Guid>> _roleManager;
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DbSeeder>? _logger;

        public DbSeeder(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole<Guid>> roleManager,
            AppDbContext context,
            IConfiguration configuration,
            ILogger<DbSeeder>? logger = null)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task EnsureEssentialSeedAsync()
        {
            await SeedRolesAsync();
            var adminUser = await SeedAdminUserAsync();
            await SeedCategoriesAsync();
            await SeedFeeSettingsAsync(adminUser?.Id);
        }

        public async Task SeedDemoDataIfRequestedAsync()
        {
            if (string.Equals(_configuration["Seed:DemoData"], "true", StringComparison.OrdinalIgnoreCase))
            {
                await SeedDemoDataAsync();
            }
        }

        public async Task SeedAsync()
        {
            await EnsureEssentialSeedAsync();
            await SeedDemoDataIfRequestedAsync();
        }

        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var seeder = scope.ServiceProvider.GetRequiredService<DbSeeder>();
            await seeder.SeedAsync();
        }

        private async Task SeedRolesAsync()
        {
            string[] roles = { "Admin", "User" };
            foreach (var roleName in roles)
            {
                if (!await _roleManager.RoleExistsAsync(roleName))
                {
                    await _roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
                    _logger?.LogInformation("Seeded role: {Role}", roleName);
                }
            }
        }

        private async Task<ApplicationUser?> SeedAdminUserAsync()
        {
            var adminEmail = _configuration["Seed:AdminEmail"];
            var adminPassword = _configuration["Seed:AdminPassword"];

            if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            {
                _logger?.LogError("Seed:AdminEmail or Seed:AdminPassword not configured in user-secrets or configuration. Skipping admin user creation. Ensure credentials are set in configuration or user-secrets; never hardcode passwords.");
                return null;
            }

            var adminUser = await _userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "System Administrator",
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow,
                    IsBlocked = false
                };

                var result = await _userManager.CreateAsync(adminUser, adminPassword);
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(adminUser, "Admin");
                    await _userManager.AddToRoleAsync(adminUser, "User");
                    _logger?.LogInformation("Seeded Admin user: {Email}", adminEmail);
                }
                else
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    _logger?.LogError("Failed to create Admin user: {Errors}", errors);
                }
            }
            else
            {
                if (!await _userManager.IsInRoleAsync(adminUser, "Admin"))
                {
                    await _userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            return adminUser;
        }

        private async Task SeedCategoriesAsync()
        {
            string[] categories =
            {
                "Electronics",
                "Fashion",
                "Home & Garden",
                "Books",
                "Sports",
                "Toys & Kids",
                "Vehicles & Accessories",
                "Other"
            };

            foreach (var name in categories)
            {
                if (!await _context.Categories.AnyAsync(c => c.Name == name))
                {
                    await _context.Categories.AddAsync(new Category
                    {
                        Name = name,
                        IsActive = true
                    });
                    _logger?.LogInformation("Seeded Category: {Category}", name);
                }
            }

            await _context.SaveChangesAsync();
        }

        private async Task SeedFeeSettingsAsync(Guid? adminUserId)
        {
            var feeSettings = await _context.FeeSettings.FirstOrDefaultAsync(f => f.Id == 1);
            if (feeSettings == null)
            {
                await _context.FeeSettings.AddAsync(new FeeSettings
                {
                    Id = 1,
                    SwapFeePerParty = 30m,
                    SaleCommissionPercent = 5m,
                    ShippingFee = 50m,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedByUserID = adminUserId
                });

                await _context.SaveChangesAsync();
                _logger?.LogInformation("Seeded FeeSettings row (Swap: 30, Commission: 5%, Shipping: 50).");
            }
        }

        private async Task SeedDemoDataAsync()
        {
            // Demo User 1
            const string user1Email = "user1@swapit.local";
            var user1 = await _userManager.FindByEmailAsync(user1Email);
            if (user1 == null)
            {
                user1 = new ApplicationUser
                {
                    UserName = user1Email,
                    Email = user1Email,
                    FullName = "Ahmed Mansour",
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow,
                    IsBlocked = false
                };

                var res = await _userManager.CreateAsync(user1, "P@ssword123!");
                if (res.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user1, "User");

                    await _context.Addresses.AddAsync(new Address
                    {
                        Label = "Home",
                        Street = "15 Abbas El Akkad St.",
                        City = "Nasr City",
                        Governorate = "Cairo",
                        PhoneNumber = "01012345678",
                        IsDefault = true,
                        UserId = user1.Id
                    });
                }
            }

            // Demo User 2
            const string user2Email = "user2@swapit.local";
            var user2 = await _userManager.FindByEmailAsync(user2Email);
            if (user2 == null)
            {
                user2 = new ApplicationUser
                {
                    UserName = user2Email,
                    Email = user2Email,
                    FullName = "Sara Ibrahim",
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow,
                    IsBlocked = false
                };

                var res = await _userManager.CreateAsync(user2, "P@ssword123!");
                if (res.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user2, "User");

                    await _context.Addresses.AddAsync(new Address
                    {
                        Label = "Office",
                        Street = "22 Mossadak St.",
                        City = "Dokki",
                        Governorate = "Giza",
                        PhoneNumber = "01198765432",
                        IsDefault = true,
                        UserId = user2.Id
                    });
                }
            }

            await _context.SaveChangesAsync();

            // Sample Demo Listings if none exist
            if (!await _context.Listings.AnyAsync())
            {
                var electronics = await _context.Categories.FirstOrDefaultAsync(c => c.Name == "Electronics");
                var fashion = await _context.Categories.FirstOrDefaultAsync(c => c.Name == "Fashion");
                var sports = await _context.Categories.FirstOrDefaultAsync(c => c.Name == "Sports");

                if (user1 != null && electronics != null)
                {
                    var l1 = new Listing
                    {
                        Title = "iPhone 13 Pro 128GB Sierra Blue",
                        Description = "Excellent condition iPhone 13 Pro with 88% battery health, original box and charging cable.",
                        Condition = ItemCondition.Good,
                        Governorate = "Cairo",
                        ListingType = ListingType.Sale,
                        Price = 22000m,
                        Status = ListingStatus.Active,
                        OwnerId = user1.Id,
                        CategoryId = electronics.Id,
                        CreatedAt = DateTime.UtcNow.AddDays(-3),
                        ListingImages = new List<ListingImage>
                        {
                            new() { ImagePath = "/images/placeholder.svg", IsCover = true, SortOrder = 1 }
                        }
                    };
                    await _context.Listings.AddAsync(l1);
                }

                if (user1 != null && fashion != null)
                {
                    var l2 = new Listing
                    {
                        Title = "Genuine Vintage Leather Jacket - Brown (L)",
                        Description = "Real cowhide vintage biker jacket, size L. Worn twice, like brand new.",
                        Condition = ItemCondition.LikeNew,
                        Governorate = "Cairo",
                        ListingType = ListingType.Both,
                        Price = 1800m,
                        AcceptAnyCategory = false,
                        WantedDescription = "Interested in winter wool coats or branded hoodies (size L).",
                        CashTopUp = 0m,
                        Status = ListingStatus.Active,
                        OwnerId = user1.Id,
                        CategoryId = fashion.Id,
                        CreatedAt = DateTime.UtcNow.AddDays(-2),
                        ListingImages = new List<ListingImage>
                        {
                            new() { ImagePath = "/images/placeholder.svg", IsCover = true, SortOrder = 1 }
                        },
                        ListingAcceptedCategories = new List<ListingAcceptedCategory>
                        {
                            new() { CategoryId = fashion.Id }
                        }
                    };
                    await _context.Listings.AddAsync(l2);
                }

                if (user2 != null && electronics != null)
                {
                    var l3 = new Listing
                    {
                        Title = "PlayStation 5 Disc Edition + 2 DualSense Controllers",
                        Description = "Clean PS5 console with box, cables, and 2 original controllers. Looking to swap for a gaming laptop.",
                        Condition = ItemCondition.LikeNew,
                        Governorate = "Giza",
                        ListingType = ListingType.Swap,
                        AcceptAnyCategory = true,
                        WantedDescription = "Looking for a modern gaming laptop (RTX 3060 or better) or high-end GPU.",
                        CashTopUp = 2000m,
                        Status = ListingStatus.Active,
                        OwnerId = user2.Id,
                        CategoryId = electronics.Id,
                        CreatedAt = DateTime.UtcNow.AddDays(-1),
                        ListingImages = new List<ListingImage>
                        {
                            new() { ImagePath = "/images/placeholder.svg", IsCover = true, SortOrder = 1 }
                        }
                    };
                    await _context.Listings.AddAsync(l3);
                }

                if (user2 != null && sports != null)
                {
                    var l4 = new Listing
                    {
                        Title = "Trek Mountain Bike 29-Inch Hydraulic Brakes",
                        Description = "Reliable mountain bike with Shimano gears and hydraulic disc brakes.",
                        Condition = ItemCondition.Good,
                        Governorate = "Giza",
                        ListingType = ListingType.Sale,
                        Price = 6500m,
                        Status = ListingStatus.Active,
                        OwnerId = user2.Id,
                        CategoryId = sports.Id,
                        CreatedAt = DateTime.UtcNow,
                        ListingImages = new List<ListingImage>
                        {
                            new() { ImagePath = "/images/placeholder.svg", IsCover = true, SortOrder = 1 }
                        }
                    };
                    await _context.Listings.AddAsync(l4);
                }

                await _context.SaveChangesAsync();
                _logger?.LogInformation("Seeded demo listings.");
            }
        }
    }
}
