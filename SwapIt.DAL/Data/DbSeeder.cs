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
    /// <summary>
    /// Database seeder that initializes essential system data and optional demo data on application startup.
    /// Distinguishes between production essentials (roles, admin, categories, fee settings) and dev demo datasets.
    /// </summary>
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

        /// <summary>
        /// Seeds mandatory foundational data required in every environment (Production, Staging, Development).
        /// Seeds Identity Roles ("Admin", "User"), the initial Admin account, system categories, and FeeSettings.
        /// </summary>
        public async Task EnsureEssentialSeedAsync()
        {
            await SeedRolesAsync();
            var adminUser = await SeedAdminUserAsync();
            await SeedCategoriesAsync();
            await SeedFeeSettingsAsync(adminUser?.Id);
            await EnsureWalletsForAllUsersAsync();
        }

        /// <summary>
        /// Conditionally seeds rich mock marketplace data (demo users, listings, proposals, orders, reviews).
        /// Runs ONLY when configuration key 'Seed:DemoData' is set to 'true'.
        /// </summary>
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

                await using var transaction = await _context.Database.BeginTransactionAsync();
                var result = await _userManager.CreateAsync(adminUser, adminPassword);
                if (result.Succeeded)
                    result = await _userManager.AddToRolesAsync(adminUser, new[] { "Admin", "User" });

                if (!result.Succeeded)
                {
                    _logger?.LogError("Failed to initialize the administrator: {Codes}", string.Join(", ", result.Errors.Select(e => e.Code)));
                    return null;
                }

                await transaction.CommitAsync();
            }
            else if (!await _userManager.IsInRoleAsync(adminUser, "Admin"))
            {
                _logger?.LogError("The configured admin email belongs to an existing non-admin account. Choose a separate email for the initial administrator.");
                return null;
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
            const string markerEmail = "demo1@swapit.test";
            if (await _userManager.FindByEmailAsync(markerEmail) != null)
            {
                _logger?.LogInformation("Demo data already exists (found marker user {Email}). Skipping demo seeding.", markerEmail);
                return;
            }

            var demoPassword = _configuration["Seed:DemoUserPassword"];
            if (string.IsNullOrWhiteSpace(demoPassword))
            {
                _logger?.LogWarning("Configuration key 'Seed:DemoUserPassword' is not set. Skipping demo data creation. Set it via user-secrets: dotnet user-secrets set \"Seed:DemoUserPassword\" \"<password>\" --project SwapIt.PL");
                return;
            }

            _logger?.LogInformation("Starting development demo dataset seeding...");

            // 1. Categories lookup
            var catElectronics = await _context.Categories.FirstAsync(c => c.Name == "Electronics");
            var catFashion = await _context.Categories.FirstAsync(c => c.Name == "Fashion");
            var catHome = await _context.Categories.FirstAsync(c => c.Name == "Home & Garden");
            var catBooks = await _context.Categories.FirstAsync(c => c.Name == "Books");
            var catSports = await _context.Categories.FirstAsync(c => c.Name == "Sports");
            var catToys = await _context.Categories.FirstAsync(c => c.Name == "Toys & Kids");
            var catVehicles = await _context.Categories.FirstAsync(c => c.Name == "Vehicles & Accessories");
            var catOther = await _context.Categories.FirstAsync(c => c.Name == "Other");

            // 2. FeeSettings lookup
            var feeSettings = await _context.FeeSettings.FirstOrDefaultAsync(f => f.Id == 1) ?? new FeeSettings
            {
                Id = 1,
                SwapFeePerParty = 30m,
                SaleCommissionPercent = 5m,
                ShippingFee = 50m
            };

            // 3. Create 10 Demo Users
            var demoUserData = new (string Email, string FullName, string Phone, (string Label, string Street, string City, string Gov) Primary, (string Label, string Street, string City, string Gov)? Secondary)[]
            {
                ("demo1@swapit.test", "Omar Farooq", "01012345671", ("Home", "15 Abbas El Akkad St.", "Nasr City", "Cairo"), ("Office", "42 Mossadak St.", "Dokki", "Giza")),
                ("demo2@swapit.test", "Nour El-Din", "01123456782", ("Apartment", "8 Gezira St.", "Zamalek", "Cairo"), ("Studio", "Building 4, Block 9", "Sheikh Zayed", "Giza")),
                ("demo3@swapit.test", "Youssef Hassan", "01234567893", ("Residence", "14 Albert Al Awal St.", "Smouha", "Alexandria"), null),
                ("demo4@swapit.test", "Mariam Adel", "01545678904", ("Villa 7", "Geish St.", "Mansoura", "Dakahlia"), ("Clinic", "Port Said St.", "Talkha", "Dakahlia")),
                ("demo5@swapit.test", "Tarek Mahmoud", "01056789015", ("Family Home", "Nahas St.", "Tanta", "Gharbia"), null),
                ("demo6@swapit.test", "Layla Mostafa", "01167890126", ("House", "Talaat Harb St.", "Zagazig", "Sharqia"), ("Workshop", "Industrial Area B4", "10th of Ramadan", "Sharqia")),
                ("demo7@swapit.test", "Karim Fouad", "01278901237", ("Apartment 3", "23rd of July St.", "Port Fouad", "Port Said"), null),
                ("demo8@swapit.test", "Salma Sherif", "01589012348", ("Home", "Shohadaa Square", "Arbaeen", "Suez"), null),
                ("demo9@swapit.test", "Ziad Nabil", "01090123459", ("Riverside Flat", "Abtal El Tahrir St.", "City Center", "Aswan"), null),
                ("demo10@swapit.test", "Dina Ezzat", "01101234560", ("Residence", "Corniche El Nil", "Karnak", "Luxor"), ("Design Studio", "Television St.", "New Luxor", "Luxor"))
            };

            var users = new List<ApplicationUser>();
            var defaultAddresses = new Dictionary<Guid, Address>();

            foreach (var item in demoUserData)
            {
                var user = new ApplicationUser
                {
                    UserName = item.Email,
                    Email = item.Email,
                    FullName = item.FullName,
                    PhoneNumber = item.Phone,
                    EmailConfirmed = true,
                    PhoneNumberConfirmed = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-30),
                    IsBlocked = false
                };

                var createRes = await _userManager.CreateAsync(user, demoPassword);
                if (!createRes.Succeeded)
                {
                    var err = string.Join("; ", createRes.Errors.Select(e => e.Description));
                    _logger?.LogError("Failed to create demo user {Email}: {Errors}", item.Email, err);
                    continue;
                }

                await _userManager.AddToRoleAsync(user, "User");
                users.Add(user);

                var primaryAddr = new Address
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    Label = item.Primary.Label,
                    Street = item.Primary.Street,
                    City = item.Primary.City,
                    Governorate = item.Primary.Gov,
                    PhoneNumber = item.Phone,
                    IsDefault = true
                };
                await _context.Addresses.AddAsync(primaryAddr);
                defaultAddresses[user.Id] = primaryAddr;

                if (item.Secondary.HasValue)
                {
                    var sec = item.Secondary.Value;
                    var secondaryAddr = new Address
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.Id,
                        Label = sec.Label,
                        Street = sec.Street,
                        City = sec.City,
                        Governorate = sec.Gov,
                        PhoneNumber = item.Phone,
                        IsDefault = false
                    };
                    await _context.Addresses.AddAsync(secondaryAddr);
                }
            }

            await _context.SaveChangesAsync();

            if (users.Count < 10)
            {
                _logger?.LogError("Unable to proceed with demo data seeding: expected 10 users, created {Count}.", users.Count);
                return;
            }

            var u1 = users[0];  // Omar Farooq (Cairo)
            var u2 = users[1];  // Nour El-Din (Giza)
            var u3 = users[2];  // Youssef Hassan (Alexandria)
            var u4 = users[3];  // Mariam Adel (Dakahlia)
            var u5 = users[4];  // Tarek Mahmoud (Gharbia)
            var u6 = users[5];  // Layla Mostafa (Sharqia)
            var u7 = users[6];  // Karim Fouad (Port Said)
            var u8 = users[7];  // Salma Sherif (Suez)
            var u9 = users[8];  // Ziad Nabil (Aswan)
            var u10 = users[9]; // Dina Ezzat (Luxor)

            // 4. Create ~40 Listings
            // We store them in an array to easily reference them for orders and proposals.
            var listings = new Listing[40];

            // Helper to build listings with 1-3 images and accepted categories
            Listing BuildListing(
                Guid ownerId,
                Guid categoryId,
                string title,
                string description,
                ItemCondition condition,
                string governorate,
                ListingType type,
                decimal? price,
                ListingStatus status,
                bool acceptAnyCat,
                string? wantedDesc,
                decimal cashTopUp,
                int dayOffset,
                string coverSvg,
                int imageCount = 2,
                Guid[]? acceptedCategoryIds = null)
            {
                var l = new Listing
                {
                    Id = Guid.NewGuid(),
                    OwnerId = ownerId,
                    CategoryId = categoryId,
                    Title = title,
                    Description = description,
                    Condition = condition,
                    Governorate = governorate,
                    ListingType = type,
                    Price = price,
                    Status = status,
                    AcceptAnyCategory = acceptAnyCat,
                    WantedDescription = wantedDesc,
                    CashTopUp = cashTopUp,
                    CreatedAt = DateTime.UtcNow.AddDays(dayOffset),
                    IsDeleted = false
                };

                l.ListingImages.Add(new ListingImage
                {
                    Id = Guid.NewGuid(),
                    ImagePath = coverSvg,
                    IsCover = true,
                    SortOrder = 1
                });

                if (imageCount >= 2)
                {
                    l.ListingImages.Add(new ListingImage
                    {
                        Id = Guid.NewGuid(),
                        ImagePath = "/images/placeholder.svg",
                        IsCover = false,
                        SortOrder = 2
                    });
                }

                if (imageCount >= 3)
                {
                    l.ListingImages.Add(new ListingImage
                    {
                        Id = Guid.NewGuid(),
                        ImagePath = "/images/placeholder.svg",
                        IsCover = false,
                        SortOrder = 3
                    });
                }

                if (!acceptAnyCat && acceptedCategoryIds != null)
                {
                    foreach (var catId in acceptedCategoryIds)
                    {
                        l.ListingAcceptedCategories.Add(new ListingAcceptedCategory
                        {
                            CategoryId = catId
                        });
                    }
                }

                return l;
            }

            // User 1 (Omar Farooq) - 11 listings
            listings[0] = BuildListing(u1.Id, catElectronics.Id, "Keychron K2 V2 Wireless Mechanical Keyboard (Brown Switches)",
                "RGB backlit wireless mechanical keyboard with Gateron brown tactile switches. Supports Mac and Windows with Bluetooth 5.1 and Type-C wired mode. Barely used with original box and extra keycaps.",
                ItemCondition.LikeNew, "Cairo", ListingType.Sale, 2400m, ListingStatus.Reserved, true, null, 0m, -12, "/uploads/listings/electronics.svg", 3);

            listings[1] = BuildListing(u1.Id, catSports.Id, "Wilson Pro Staff 97 v14 Performance Tennis Racket (315g)",
                "Precision tennis racket strung with Luxilon ALU Power at 52 lbs. Grip size 3 (4 3/8). Normal light cosmetic wear on bumper guard, excellent frame integrity and feel.",
                ItemCondition.Good, "Cairo", ListingType.Both, 4500m, ListingStatus.Reserved, false, "Looking for road cycling shoes (size 43) or Garmin watch", 300m, -11, "/uploads/listings/sports.svg", 2, new[] { catSports.Id, catElectronics.Id });

            listings[2] = BuildListing(u1.Id, catBooks.Id, "A Game of Thrones 5-Book Boxed Collector's Edition",
                "Complete leather-cloth boxed edition of George R.R. Martin's A Song of Ice and Fire. Pristine pages, never fully read, display shelf condition.",
                ItemCondition.LikeNew, "Cairo", ListingType.Sale, 650m, ListingStatus.Active, true, null, 0m, -10, "/uploads/listings/books.svg", 2);

            listings[3] = BuildListing(u1.Id, catElectronics.Id, "Dell UltraSharp 27-Inch 4K UHD USB-C Hub Monitor (U2723QE)",
                "Stunning IPS Black technology with 2000:1 contrast ratio, 90W USB-C power delivery, and built-in RJ45 Ethernet. Perfect for designers and software engineers. Original stand and packaging.",
                ItemCondition.LikeNew, "Cairo", ListingType.Sale, 14000m, ListingStatus.Sold, true, null, 0m, -9, "/uploads/listings/electronics.svg", 3);

            listings[4] = BuildListing(u1.Id, catSports.Id, "Garmin Forerunner 255 GPS Running Smartwatch - Slate Grey",
                "Advanced running and triathlon smartwatch with multi-band GNSS, heart rate tracking, and up to 14 days battery life. Screen protector installed from day one with extra silicone strap.",
                ItemCondition.LikeNew, "Cairo", ListingType.Sale, 8200m, ListingStatus.Sold, true, null, 0m, -8, "/uploads/listings/sports.svg", 2);

            listings[5] = BuildListing(u1.Id, catBooks.Id, "Clean Code & Refactoring by Robert C. Martin - Hardcover Set",
                "Definitive software engineering classics on agile craftsmanship and design patterns. Clean pages with no notes or highlights. Essential reading for every developer.",
                ItemCondition.Good, "Cairo", ListingType.Sale, 850m, ListingStatus.Sold, true, null, 0m, -7, "/uploads/listings/books.svg", 2);

            listings[6] = BuildListing(u1.Id, catToys.Id, "Nintendo Switch OLED Model White with Mario Kart 8 Deluxe",
                "Nintendo Switch OLED edition in white with 64GB internal storage, dock, Joy-Cons, and physical game card of Mario Kart 8 Deluxe. Minor usage, 100% functional.",
                ItemCondition.LikeNew, "Cairo", ListingType.Sale, 9800m, ListingStatus.Sold, true, null, 0m, -6, "/uploads/listings/toys.svg", 3);

            listings[7] = BuildListing(u1.Id, catOther.Id, "Yamaha Pacifica 112V Electric Guitar with Padded Gig Bag",
                "Versatile solid alder body guitar with Alnico V pickups (HSS configuration) and push-pull coil tap. Ideal for rock, blues, and jazz. Recently restrung with D'Addario 10-46.",
                ItemCondition.Good, "Cairo", ListingType.Swap, null, ListingStatus.Active, true, "Open to gym gear or dumbbells", 0m, -5, "/uploads/listings/other.svg", 2);

            listings[8] = BuildListing(u1.Id, catSports.Id, "Trek Domane AL 2 Disc Road Bike 54cm - Gloss Black",
                "Lightweight aluminum frame with carbon fork, Shimano 2x8 drivetrain, and mechanical disc brakes. Endurance geometry for long, comfortable road rides.",
                ItemCondition.LikeNew, "Cairo", ListingType.Both, 18500m, ListingStatus.Reserved, false, "E-reader or tablet with cash difference", 0m, -4, "/uploads/listings/sports.svg", 3, new[] { catBooks.Id, catElectronics.Id });

            listings[9] = BuildListing(u1.Id, catElectronics.Id, "Sony WH-1000XM5 Wireless Noise Canceling Headphones - Silver",
                "Industry-leading active noise cancellation with 8 microphones, LDAC high-res audio, and 30-hour battery life. Complete with carry case, 3.5mm cable, and USB-C cable.",
                ItemCondition.LikeNew, "Cairo", ListingType.Swap, null, ListingStatus.Active, false, "Looking for iPad Air or Galaxy Tab S8", 1000m, -3, "/uploads/listings/electronics.svg", 2, new[] { catElectronics.Id });

            listings[10] = BuildListing(u1.Id, catHome.Id, "Dyson V11 Absolute Extra Cordless Vacuum Cleaner",
                "High suction cordless stick vacuum with intelligent LCD reporting and dynamic load sensor head. Cleaned and sanitized, battery holds full charge on boost mode.",
                ItemCondition.Good, "Cairo", ListingType.Both, 16500m, ListingStatus.Active, true, "Interested in high-end soundbar or 4K projector", 500m, -2, "/uploads/listings/home.svg", 2);

            // User 2 (Nour El-Din) - 11 listings
            listings[11] = BuildListing(u2.Id, catFashion.Id, "Zara Men Genuine Leather Biker Jacket - Black (Size L)",
                "Heavy-duty genuine cowhide motorcycle style jacket with asymmetrical zip closure, quilted shoulder accents, and silver hardware. Worn only a handful of times.",
                ItemCondition.LikeNew, "Giza", ListingType.Sale, 1850m, ListingStatus.Reserved, true, null, 0m, -12, "/uploads/listings/fashion.svg", 2);

            listings[12] = BuildListing(u2.Id, catHome.Id, "DeLonghi Dedica Deluxe Espresso Machine with Milk Frother",
                "Compact 15-bar pump espresso maker in stainless steel. Includes single/double pressurized baskets, tamper, and stainless steel milk pitcher.",
                ItemCondition.Good, "Giza", ListingType.Sale, 3900m, ListingStatus.Reserved, true, null, 0m, -11, "/uploads/listings/home.svg", 2);

            listings[13] = BuildListing(u2.Id, catElectronics.Id, "DJI Mini 2 SE Ultralight Foldable Drone Fly More Combo",
                "Sub-249g compact drone with 2.7K camera, 3-axis gimbal, 10km video transmission, and 3 intelligent flight batteries with charging hub and carrying shoulder bag.",
                ItemCondition.LikeNew, "Giza", ListingType.Sale, 12500m, ListingStatus.Sold, true, null, 0m, -10, "/uploads/listings/electronics.svg", 3);

            listings[14] = BuildListing(u2.Id, catVehicles.Id, "Garmin Dash Cam 67W 1440p Compact Wide-Angle Camera",
                "Extra wide 180-degree field of view with crisp 1440p HDR video capture and voice control. Includes 64GB endurance microSD card and dual USB car charger.",
                ItemCondition.LikeNew, "Giza", ListingType.Sale, 3200m, ListingStatus.Sold, true, null, 0m, -9, "/uploads/listings/vehicles.svg", 2);

            listings[15] = BuildListing(u2.Id, catFashion.Id, "Ray-Ban Classic Polarized Aviator Sunglasses RB3025 (58mm)",
                "Gold frame with classic G-15 green polarized lenses. 100% authentic with etched RB logo, leather case, cleaning cloth, and certificate booklet.",
                ItemCondition.LikeNew, "Giza", ListingType.Sale, 2100m, ListingStatus.Sold, true, null, 0m, -8, "/uploads/listings/fashion.svg", 2);

            listings[16] = BuildListing(u2.Id, catElectronics.Id, "Anker 737 Power Bank PowerCore 24000mAh 140W Output",
                "Massive 140W two-way fast charging with smart digital color display showing real-time power delivery. Can fast charge laptops, phones, and tablets simultaneously.",
                ItemCondition.LikeNew, "Giza", ListingType.Both, 3800m, ListingStatus.Reserved, true, "Cordless power tools or workshop gear", 0m, -7, "/uploads/listings/electronics.svg", 2);

            listings[17] = BuildListing(u2.Id, catElectronics.Id, "PlayStation 5 DualSense Wireless Controller - Midnight Black",
                "Original Sony controller with immersive haptic feedback and dynamic adaptive triggers. No stick drift, all buttons responsive and crisp.",
                ItemCondition.LikeNew, "Giza", ListingType.Both, 2600m, ListingStatus.Swapped, true, "Mountain bike or fitness equipment", 0m, -6, "/uploads/listings/electronics.svg", 2);

            listings[18] = BuildListing(u2.Id, catVehicles.Id, "Michelin Pilot Sport 4 Tyre Set 225/45 R17 (4 Units)",
                "Premium high performance tyre set with excellent wet and dry braking. Manufactured in 2024 with over 80% tread life remaining across all 4 tyres.",
                ItemCondition.Good, "Giza", ListingType.Swap, null, ListingStatus.Active, false, "18-inch alloy wheels 5x112 or roof rack", 800m, -5, "/uploads/listings/vehicles.svg", 2, new[] { catVehicles.Id });

            listings[19] = BuildListing(u2.Id, catElectronics.Id, "Apple MacBook Air 13-inch M2 Chip 256GB Midnight (8GB RAM)",
                "Liquid Retina display with 1080p FaceTime HD camera, MagSafe 3 charging, and 98% battery health. Comes with original box, 30W USB-C adapter, and cable.",
                ItemCondition.LikeNew, "Giza", ListingType.Sale, 19500m, ListingStatus.Active, true, null, 0m, -4, "/uploads/listings/electronics.svg", 3);

            listings[20] = BuildListing(u2.Id, catHome.Id, "IKEA Markus Ergonomic Office Chair with Armrests - Dark Grey",
                "High-back office desk chair with mesh backrest for ventilation and built-in lumbar support. Smooth height adjustment and lockable tilt mechanism.",
                ItemCondition.Good, "Giza", ListingType.Both, 2800m, ListingStatus.Active, true, "Standing desk converter or monitor arm", 200m, -3, "/uploads/listings/home.svg", 2);

            listings[21] = BuildListing(u2.Id, catOther.Id, "Samsonite Cosmolite 3.0 Spinner Hard Suitcase 75cm",
                "Iconic Curv material ultra-lightweight suitcase (weighs under 2.8kg). TSA 3-dial combination lock and 4 multidirectional smooth rolling wheels.",
                ItemCondition.Good, "Giza", ListingType.Sale, 5400m, ListingStatus.Inactive, true, null, 0m, -2, "/uploads/listings/other.svg", 2);

            // Users 3 to 10 - 18 listings
            listings[22] = BuildListing(u3.Id, catSports.Id, "Bowflex SelectTech 552 Adjustable Dumbbells Pair (2-24kg)",
                "Space-saving dumbbell pair replacing 15 sets of weights. Adjusts from 2 to 24 kg with a turn of the dial. Includes heavy-duty molded storage trays.",
                ItemCondition.Good, "Alexandria", ListingType.Swap, null, ListingStatus.Active, true, "Electric guitar or studio audio monitors", 200m, -14, "/uploads/listings/sports.svg", 2);

            listings[23] = BuildListing(u3.Id, catElectronics.Id, "Canon EOS R50 Mirrorless Camera with 18-45mm Lens Kit",
                "Compact 24.2 MP APS-C mirrorless camera capable of 4K 30p uncropped video recording and Dual Pixel CMOS AF II. Perfect vlogging and photography kit.",
                ItemCondition.LikeNew, "Alexandria", ListingType.Sale, 18900m, ListingStatus.Active, true, null, 0m, -13, "/uploads/listings/electronics.svg", 3);

            listings[24] = BuildListing(u4.Id, catBooks.Id, "Kindle Paperwhite 11th Gen 16GB 6.8-Inch Warm Light",
                "Waterproof e-reader with glare-free 300 ppi display and adjustable warm light. Battery lasts up to 10 weeks. Includes magnetic leather cover.",
                ItemCondition.LikeNew, "Dakahlia", ListingType.Both, 3500m, ListingStatus.Reserved, true, "Road bike or premium cycling gear", 1500m, -12, "/uploads/listings/books.svg", 2);

            listings[25] = BuildListing(u4.Id, catHome.Id, "Philips Airfryer XXL Smart Sensing Technology 1.4kg",
                "Automatic cooking temperature adjustment with fat removal technology. Basket capacity fits a whole chicken. Barely used, non-stick interior spotless.",
                ItemCondition.Good, "Dakahlia", ListingType.Sale, 5200m, ListingStatus.Active, true, null, 0m, -11, "/uploads/listings/home.svg", 2);

            listings[26] = BuildListing(u5.Id, catHome.Id, "Bosch Cordless Drill and Screwdriver Kit 18V with Case",
                "Compact brushless drill with 2-speed planetary gearbox, 20+1 torque settings, two 2.0Ah lithium-ion batteries, charger, and 30-piece accessory set.",
                ItemCondition.Good, "Gharbia", ListingType.Both, 3600m, ListingStatus.Reserved, true, "High wattage power bank or USB-C charger", 0m, -10, "/uploads/listings/home.svg", 2);

            listings[27] = BuildListing(u5.Id, catElectronics.Id, "Samsung 34-Inch Ultra-Wide Curved Gaming Monitor 144Hz",
                "WQHD 3440x1440 resolution with 1500R curvature, AMD FreeSync Premium, and 1ms response time. Immersive visual canvas for gaming and multitasking.",
                ItemCondition.Good, "Gharbia", ListingType.Sale, 11500m, ListingStatus.Active, true, null, 0m, -9, "/uploads/listings/electronics.svg", 2);

            listings[28] = BuildListing(u6.Id, catSports.Id, "Decathlon Rockrider ST 530 Mountain Bike 27.5-Inch",
                "Single-chainring 1x9 speed drivetrain with hydraulic disc brakes and 120mm adjustable front suspension fork. Tuned and ready for trails.",
                ItemCondition.Good, "Sharqia", ListingType.Swap, null, ListingStatus.Swapped, true, "PS5 accessories or gaming gear", 500m, -8, "/uploads/listings/sports.svg", 2);

            listings[29] = BuildListing(u6.Id, catFashion.Id, "Nike Air Jordan 1 Retro High OG Chicago - Size 43",
                "Iconic varsity red, black, and white colorway. Deadstock brand new condition in box with extra white and red laces. 100% authentic collectible sneakers.",
                ItemCondition.New, "Sharqia", ListingType.Sale, 6800m, ListingStatus.Active, true, null, 0m, -7, "/uploads/listings/fashion.svg", 3);

            listings[30] = BuildListing(u7.Id, catVehicles.Id, "Thule Roof Bike Carrier ProRide 598 with Lock System",
                "Roof-mounted upright bike rack with automatic frame clamp and torque limiter dial. Fits bike frames up to 100mm and locks bike to rack and rack to roof bars.",
                ItemCondition.Good, "Port Said", ListingType.Both, 4200m, ListingStatus.Active, false, "Action camera or Sony audio headphones", 400m, -6, "/uploads/listings/vehicles.svg", 2, new[] { catElectronics.Id });

            listings[31] = BuildListing(u7.Id, catFashion.Id, "Massimo Dutti Slim Fit Italian Wool Suit - Navy Blue (48R)",
                "Super 120s pure wool fabric tailored in Portugal. Two-button single-breasted blazer and matching flat-front trousers. Freshly dry-cleaned.",
                ItemCondition.LikeNew, "Port Said", ListingType.Sale, 4600m, ListingStatus.Active, true, null, 0m, -5, "/uploads/listings/fashion.svg", 2);

            listings[32] = BuildListing(u8.Id, catHome.Id, "Bosch High Pressure Washer UniversalAquatak 135",
                "135-bar pump with 3-in-1 nozzle (fan, rotary, and pencil jet) and high-pressure detergent foam applicator. Cleans patios, cars, and driveways effortlessly.",
                ItemCondition.Good, "Suez", ListingType.Swap, null, ListingStatus.Active, true, "Car accessories or high performance tyres", 0m, -4, "/uploads/listings/home.svg", 2);

            listings[33] = BuildListing(u8.Id, catFashion.Id, "Tommy Hilfiger Classic Water-Resistant Hooded Parka - Khaki (M)",
                "Warm winter parka with faux-fur detachable hood trim, storm cuffs, and fleece-lined handwarmer pockets. Water repellent and windproof shell.",
                ItemCondition.Good, "Suez", ListingType.Sale, 2900m, ListingStatus.Active, true, null, 0m, -3, "/uploads/listings/fashion.svg", 2);

            listings[34] = BuildListing(u9.Id, catBooks.Id, "The Pragmatic Programmer 20th Anniversary Edition",
                "Your journey to mastery by David Thomas and Andrew Hunt. Classic insights into refactoring, domain modeling, and testing. Clean unmarked copy.",
                ItemCondition.LikeNew, "Aswan", ListingType.Swap, null, ListingStatus.Active, true, "Kindle accessories or mechanical keyboard parts", 50m, -5, "/uploads/listings/books.svg", 2);

            listings[35] = BuildListing(u9.Id, catToys.Id, "LEGO Icons Porsche 911 2-in-1 Turbo & Targa Set (10295)",
                "1,458 piece buildable collector model featuring rear-mounted air-cooled engine, working steering, gearstick, and emergency brake. Box sealed in plastic wrap.",
                ItemCondition.New, "Aswan", ListingType.Sale, 4900m, ListingStatus.Active, true, null, 0m, -4, "/uploads/listings/toys.svg", 3);

            listings[36] = BuildListing(u10.Id, catBooks.Id, "Designing Data-Intensive Applications by Martin Kleppmann",
                "The big ideas behind reliable, scalable, and maintainable distributed data systems. Perfect handbook for backend and platform engineers.",
                ItemCondition.LikeNew, "Luxor", ListingType.Swap, null, ListingStatus.Active, true, "Kitchen appliances or blender", 100m, -6, "/uploads/listings/books.svg", 2);

            listings[37] = BuildListing(u10.Id, catOther.Id, "Original 70s Retro Casio Quartz Digital Watch in Box",
                "Vintage collector digital timepiece with stainless steel bracelet, day-date calendar, and amber backlight. New battery installed.",
                ItemCondition.Fair, "Luxor", ListingType.Sale, 1200m, ListingStatus.Inactive, true, null, 0m, -5, "/uploads/listings/other.svg", 2);

            listings[38] = BuildListing(u10.Id, catBooks.Id, "Steve Jobs Biography by Walter Isaacson - Original English",
                "Comprehensive and bestselling authorized biography of Apple co-founder Steve Jobs. Hardcover with dust jacket in good condition.",
                ItemCondition.Good, "Luxor", ListingType.Sale, 350m, ListingStatus.Inactive, true, null, 0m, -4, "/uploads/listings/books.svg", 2);

            listings[39] = BuildListing(u3.Id, catFashion.Id, "Adidas Ultraboost Light Running Shoes - Core Black (Size 42)",
                "Featuring Light BOOST cushioning with Continental rubber outsole for supreme energy return and grip. Clean soles with minimal running wear.",
                ItemCondition.LikeNew, "Alexandria", ListingType.Sale, 3400m, ListingStatus.Active, true, null, 0m, -2, "/uploads/listings/fashion.svg", 2);

            await _context.Listings.AddRangeAsync(listings);
            await _context.SaveChangesAsync();
            _logger?.LogInformation("Seeded 40 demo listings across all categories and types.");

            // 5. Create Swap Proposals (every status: Pending, Accepted, Rejected, Cancelled, Closed, Expired)
            var proposals = new SwapProposal[8];

            // Proposal 0 (Pending)
            proposals[0] = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = listings[7].Id,  // Yamaha Guitar (demo1)
                OfferedListingId = listings[22].Id, // Bowflex Dumbbells (demo3)
                ProposerId = u3.Id,
                CashTopUpAtProposal = 200m,
                Message = "Hello Omar, I'd love to swap my Bowflex adjustable dumbbells for your Yamaha guitar, plus 200 EGP cash top-up.",
                Status = ProposalStatus.Pending,
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            };

            // Proposal 1 (Accepted -> Swap Order 1: AwaitingConfirmation)
            proposals[1] = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = listings[8].Id,   // Trek Road Bike (demo1)
                OfferedListingId = listings[24].Id,  // Kindle Paperwhite (demo4)
                ProposerId = u4.Id,
                CashTopUpAtProposal = 1500m,
                Message = "Offering my Kindle Paperwhite plus 1,500 EGP cash top-up for the Trek road bike.",
                Status = ProposalStatus.Accepted,
                ResponseReason = "Great offer, let's swap!",
                CreatedAt = DateTime.UtcNow.AddDays(-4),
                RespondedAt = DateTime.UtcNow.AddDays(-3)
            };

            // Proposal 2 (Accepted -> Swap Order 2: Shipped)
            proposals[2] = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = listings[16].Id,  // Anker 737 Power Bank (demo2)
                OfferedListingId = listings[26].Id,  // Bosch Drill (demo5)
                ProposerId = u5.Id,
                CashTopUpAtProposal = 0m,
                Message = "Proposing an even swap: Bosch cordless 18V drill kit for the Anker 140W power bank.",
                Status = ProposalStatus.Accepted,
                ResponseReason = "Agreed, deal confirmed.",
                CreatedAt = DateTime.UtcNow.AddDays(-5),
                RespondedAt = DateTime.UtcNow.AddDays(-4)
            };

            // Proposal 3 (Accepted -> Swap Order 3: Completed)
            proposals[3] = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = listings[17].Id,  // PS5 DualSense (demo2)
                OfferedListingId = listings[28].Id,  // Decathlon MTB (demo6)
                ProposerId = u6.Id,
                CashTopUpAtProposal = 500m,
                Message = "Offering Decathlon Rockrider bike for PS5 DualSense controller with 500 EGP top-up.",
                Status = ProposalStatus.Accepted,
                ResponseReason = "Deal accepted! Excited for the mountain bike.",
                CreatedAt = DateTime.UtcNow.AddDays(-12),
                RespondedAt = DateTime.UtcNow.AddDays(-10)
            };

            // Proposal 4 (Rejected)
            proposals[4] = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = listings[9].Id,   // Sony Headphones (demo1)
                OfferedListingId = listings[30].Id,  // Thule Roof Rack (demo7)
                ProposerId = u7.Id,
                CashTopUpAtProposal = 400m,
                Message = "Offering Thule roof bike carrier with 400 EGP top-up for your Sony headphones.",
                Status = ProposalStatus.Rejected,
                ResponseReason = "Thank you for the proposal, but I am specifically looking for a tablet or iPad.",
                CreatedAt = DateTime.UtcNow.AddDays(-4),
                RespondedAt = DateTime.UtcNow.AddDays(-3)
            };

            // Proposal 5 (Cancelled)
            proposals[5] = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = listings[18].Id,  // Michelin Tyres (demo2)
                OfferedListingId = listings[32].Id,  // Bosch Pressure Washer (demo8)
                ProposerId = u8.Id,
                CashTopUpAtProposal = 0m,
                Message = "Would you like to swap your Michelin tyres for my Bosch pressure washer?",
                Status = ProposalStatus.Cancelled,
                ResponseReason = "Cancelled by proposer: acquired alternative set locally.",
                CreatedAt = DateTime.UtcNow.AddDays(-3),
                RespondedAt = DateTime.UtcNow.AddDays(-2)
            };

            // Proposal 6 (Closed)
            proposals[6] = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = listings[23].Id,  // Canon EOS R50 (demo3)
                OfferedListingId = listings[34].Id,  // Pragmatic Programmer (demo9)
                ProposerId = u9.Id,
                CashTopUpAtProposal = 50m,
                Message = "Offering book plus small top up.",
                Status = ProposalStatus.Closed,
                ResponseReason = "Closed automatically: listing no longer accepting proposals.",
                CreatedAt = DateTime.UtcNow.AddDays(-6),
                RespondedAt = DateTime.UtcNow.AddDays(-5)
            };

            // Proposal 7 (Expired)
            proposals[7] = new SwapProposal
            {
                Id = Guid.NewGuid(),
                TargetListingId = listings[25].Id,  // Philips Airfryer (demo4)
                OfferedListingId = listings[36].Id,  // Designing Data-Intensive Apps (demo10)
                ProposerId = u10.Id,
                CashTopUpAtProposal = 100m,
                Message = "Would you consider a swap for this technical classic book?",
                Status = ProposalStatus.Expired,
                ResponseReason = "Proposal expired after 7 days without response.",
                CreatedAt = DateTime.UtcNow.AddDays(-8),
                RespondedAt = DateTime.UtcNow.AddDays(-1)
            };

            await _context.SwapProposals.AddRangeAsync(proposals);
            await _context.SaveChangesAsync();
            _logger?.LogInformation("Seeded 8 swap proposals across all statuses.");

            // 6. Create Orders: 12 Sale Orders (all statuses + completed) and 3 Swap Orders
            var orders = new List<Order>();

            // Sale Order helper
            Order CreateSaleOrder(
                string orderNumber,
                OrderStatus status,
                PaymentMethod paymentMethod,
                PaymentStatus paymentStatus,
                Listing listing,
                ApplicationUser buyer,
                Address buyerAddress,
                ApplicationUser seller,
                int createdDayOffset,
                string? courier = null,
                string? tracking = null,
                int? shippedHourOffset = null,
                int? deliveredHourOffset = null,
                int? completedHourOffset = null,
                string? cancelReason = null,
                Guid? cancelledByUserId = null)
            {
                var price = Math.Round(listing.Price ?? 0m, 2, MidpointRounding.AwayFromZero);
                var commPercent = Math.Round(feeSettings.SaleCommissionPercent, 2, MidpointRounding.AwayFromZero);
                var commAmount = Math.Round(price * (commPercent / 100m), 2, MidpointRounding.AwayFromZero);
                var shipping = Math.Round(feeSettings.ShippingFee, 2, MidpointRounding.AwayFromZero);
                var total = Math.Round(price + shipping, 2, MidpointRounding.AwayFromZero);
                var sellerEarnings = Math.Round(price - commAmount, 2, MidpointRounding.AwayFromZero);

                var orderId = Guid.NewGuid();
                var createdAt = DateTime.UtcNow.AddDays(createdDayOffset);

                var o = new Order
                {
                    Id = orderId,
                    OrderNumber = orderNumber,
                    Type = OrderType.Sale,
                    Status = status,
                    PaymentMethod = paymentMethod,
                    PaymentStatus = paymentStatus,
                    ItemPrice = price,
                    CommissionPercent = commPercent,
                    CommissionAmount = commAmount,
                    ShippingFee = shipping,
                    TotalAmount = total,
                    DeliveryAddressLabel = buyerAddress.Label,
                    DeliveryStreet = buyerAddress.Street,
                    DeliveryCity = buyerAddress.City,
                    DeliveryGovernorate = buyerAddress.Governorate,
                    DeliveryPhoneNumber = buyerAddress.PhoneNumber,
                    CourierName = courier,
                    TrackingNumber = tracking,
                    ShippedAt = shippedHourOffset.HasValue ? DateTime.UtcNow.AddHours(shippedHourOffset.Value) : null,
                    DeliveredAt = deliveredHourOffset.HasValue ? DateTime.UtcNow.AddHours(deliveredHourOffset.Value) : null,
                    CompletedAt = completedHourOffset.HasValue ? DateTime.UtcNow.AddHours(completedHourOffset.Value) : null,
                    CancelReason = cancelReason,
                    CancelledByUserId = cancelledByUserId,
                    CreatedAt = createdAt
                };

                // OrderItem
                o.OrderItems.Add(new OrderItem
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    ListingId = listing.Id,
                    TitleSnapshot = listing.Title,
                    PriceSnapshot = price,
                    FromUserId = seller.Id,
                    ToUserId = buyer.Id,
                    CourierName = courier,
                    TrackingNumber = tracking,
                    ShippedAt = o.ShippedAt,
                    DeliveredAt = o.DeliveredAt,
                    IsActive = true
                });

                // OrderParties
                o.OrderParties.Add(new OrderParty
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    UserId = buyer.Id,
                    Role = PartyRole.Buyer,
                    PlatformFee = 0m,
                    ShippingFee = shipping,
                    AmountToPay = total,
                    AmountToReceive = 0m,
                    AddressLabel = buyerAddress.Label,
                    Street = buyerAddress.Street,
                    City = buyerAddress.City,
                    Governorate = buyerAddress.Governorate,
                    PhoneNumber = buyerAddress.PhoneNumber,
                    DetailsConfirmed = true,
                    ReceiptConfirmed = (status == OrderStatus.Completed)
                });

                o.OrderParties.Add(new OrderParty
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    UserId = seller.Id,
                    Role = PartyRole.Seller,
                    PlatformFee = commAmount,
                    ShippingFee = 0m,
                    AmountToPay = 0m,
                    AmountToReceive = sellerEarnings,
                    Governorate = listing.Governorate,
                    DetailsConfirmed = (status != OrderStatus.Pending),
                    ReceiptConfirmed = false
                });

                // Status History
                o.OrderStatusHistories.Add(new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    FromStatus = null,
                    ToStatus = OrderStatus.Pending,
                    Note = "Order placed by buyer.",
                    ChangedByUserId = buyer.Id,
                    ChangedAt = createdAt
                });

                if (status >= OrderStatus.Confirmed && status != OrderStatus.Cancelled)
                {
                    o.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        OrderId = orderId,
                        FromStatus = OrderStatus.Pending,
                        ToStatus = OrderStatus.Confirmed,
                        Note = "Order confirmed by seller.",
                        ChangedByUserId = seller.Id,
                        ChangedAt = createdAt.AddHours(3)
                    });
                }

                if (status >= OrderStatus.Shipped && status != OrderStatus.Cancelled)
                {
                    o.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        OrderId = orderId,
                        FromStatus = OrderStatus.Confirmed,
                        ToStatus = OrderStatus.Shipped,
                        Note = $"Dispatched via {courier}.",
                        ChangedByUserId = seller.Id,
                        ChangedAt = o.ShippedAt ?? createdAt.AddDays(1)
                    });
                }

                if (status >= OrderStatus.Delivered && status != OrderStatus.Cancelled)
                {
                    o.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        OrderId = orderId,
                        FromStatus = OrderStatus.Shipped,
                        ToStatus = OrderStatus.Delivered,
                        Note = "Shipment delivered to customer address.",
                        ChangedByUserId = buyer.Id,
                        ChangedAt = o.DeliveredAt ?? createdAt.AddDays(2)
                    });
                }

                if (status == OrderStatus.Completed)
                {
                    o.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        OrderId = orderId,
                        FromStatus = OrderStatus.Delivered,
                        ToStatus = OrderStatus.Completed,
                        Note = "Buyer confirmed item receipt. Transaction completed.",
                        ChangedByUserId = buyer.Id,
                        ChangedAt = o.CompletedAt ?? createdAt.AddDays(3)
                    });
                }

                if (status == OrderStatus.Cancelled)
                {
                    o.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        OrderId = orderId,
                        FromStatus = OrderStatus.Pending,
                        ToStatus = OrderStatus.Cancelled,
                        Note = cancelReason ?? "Order cancelled.",
                        ChangedByUserId = cancelledByUserId ?? buyer.Id,
                        ChangedAt = createdAt.AddHours(5)
                    });
                }

                return o;
            }

            // Swap Order helper
            Order CreateSwapOrder(
                string orderNumber,
                OrderStatus status,
                SwapProposal proposal,
                Listing targetListing,
                Listing offeredListing,
                ApplicationUser owner,
                Address ownerAddress,
                ApplicationUser proposer,
                Address proposerAddress,
                int createdDayOffset,
                string? courier = null,
                string? tracking = null,
                int? shippedHourOffset = null,
                int? deliveredHourOffset = null,
                int? completedHourOffset = null)
            {
                var swapFee = Math.Round(feeSettings.SwapFeePerParty, 2, MidpointRounding.AwayFromZero);
                var topUp = Math.Round(proposal.CashTopUpAtProposal, 2, MidpointRounding.AwayFromZero);
                var proposerPay = Math.Round(swapFee + topUp, 2, MidpointRounding.AwayFromZero);
                var ownerPay = swapFee;
                var ownerReceive = topUp;
                var total = Math.Round(swapFee * 2 + topUp, 2, MidpointRounding.AwayFromZero);

                var orderId = Guid.NewGuid();
                var createdAt = DateTime.UtcNow.AddDays(createdDayOffset);

                var o = new Order
                {
                    Id = orderId,
                    OrderNumber = orderNumber,
                    Type = OrderType.Swap,
                    Status = status,
                    PaymentMethod = PaymentMethod.CashOnDelivery,
                    PaymentStatus = (status == OrderStatus.Completed ? PaymentStatus.Paid : PaymentStatus.Unpaid),
                    SwapProposalId = proposal.Id,
                    CashTopUp = topUp,
                    ItemPrice = null,
                    CommissionPercent = null,
                    CommissionAmount = null,
                    ShippingFee = 0m,
                    TotalAmount = total,
                    CourierName = courier,
                    TrackingNumber = tracking,
                    ShippedAt = shippedHourOffset.HasValue ? DateTime.UtcNow.AddHours(shippedHourOffset.Value) : null,
                    DeliveredAt = deliveredHourOffset.HasValue ? DateTime.UtcNow.AddHours(deliveredHourOffset.Value) : null,
                    CompletedAt = completedHourOffset.HasValue ? DateTime.UtcNow.AddHours(completedHourOffset.Value) : null,
                    CreatedAt = createdAt
                };

                // Target Item (from owner to proposer)
                o.OrderItems.Add(new OrderItem
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    ListingId = targetListing.Id,
                    TitleSnapshot = targetListing.Title,
                    PriceSnapshot = targetListing.Price,
                    FromUserId = owner.Id,
                    ToUserId = proposer.Id,
                    CourierName = courier,
                    TrackingNumber = tracking,
                    ShippedAt = o.ShippedAt,
                    DeliveredAt = o.DeliveredAt,
                    IsActive = true
                });

                // Offered Item (from proposer to owner)
                o.OrderItems.Add(new OrderItem
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    ListingId = offeredListing.Id,
                    TitleSnapshot = offeredListing.Title,
                    PriceSnapshot = offeredListing.Price,
                    FromUserId = proposer.Id,
                    ToUserId = owner.Id,
                    CourierName = courier,
                    TrackingNumber = tracking,
                    ShippedAt = o.ShippedAt,
                    DeliveredAt = o.DeliveredAt,
                    IsActive = true
                });

                // Owner Party
                var ownerConfirmed = status != OrderStatus.AwaitingConfirmation;
                o.OrderParties.Add(new OrderParty
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    UserId = owner.Id,
                    Role = PartyRole.Owner,
                    PlatformFee = swapFee,
                    ShippingFee = 0m,
                    AmountToPay = ownerPay,
                    AmountToReceive = ownerReceive,
                    AddressLabel = ownerConfirmed ? ownerAddress.Label : null,
                    Street = ownerConfirmed ? ownerAddress.Street : null,
                    City = ownerConfirmed ? ownerAddress.City : null,
                    Governorate = ownerConfirmed ? ownerAddress.Governorate : targetListing.Governorate,
                    PhoneNumber = ownerConfirmed ? ownerAddress.PhoneNumber : null,
                    DetailsConfirmed = ownerConfirmed,
                    ReceiptConfirmed = (status == OrderStatus.Completed)
                });

                // Proposer Party
                var proposerConfirmed = status != OrderStatus.AwaitingConfirmation;
                o.OrderParties.Add(new OrderParty
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    UserId = proposer.Id,
                    Role = PartyRole.Proposer,
                    PlatformFee = swapFee,
                    ShippingFee = 0m,
                    AmountToPay = proposerPay,
                    AmountToReceive = 0m,
                    AddressLabel = proposerConfirmed ? proposerAddress.Label : null,
                    Street = proposerConfirmed ? proposerAddress.Street : null,
                    City = proposerConfirmed ? proposerAddress.City : null,
                    Governorate = proposerConfirmed ? proposerAddress.Governorate : offeredListing.Governorate,
                    PhoneNumber = proposerConfirmed ? proposerAddress.PhoneNumber : null,
                    DetailsConfirmed = proposerConfirmed,
                    ReceiptConfirmed = (status == OrderStatus.Completed)
                });

                // Order Status Histories
                o.OrderStatusHistories.Add(new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    FromStatus = null,
                    ToStatus = OrderStatus.AwaitingConfirmation,
                    Note = "Swap proposal accepted. Awaiting mutual address and payment confirmation.",
                    ChangedByUserId = owner.Id,
                    ChangedAt = createdAt
                });

                if (status >= OrderStatus.Confirmed)
                {
                    o.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        OrderId = orderId,
                        FromStatus = OrderStatus.AwaitingConfirmation,
                        ToStatus = OrderStatus.Confirmed,
                        Note = "Both parties confirmed delivery details.",
                        ChangedByUserId = proposer.Id,
                        ChangedAt = createdAt.AddHours(4)
                    });
                }

                if (status >= OrderStatus.Shipped)
                {
                    o.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        OrderId = orderId,
                        FromStatus = OrderStatus.Confirmed,
                        ToStatus = OrderStatus.Shipped,
                        Note = $"Packages dispatched via {courier}.",
                        ChangedByUserId = owner.Id,
                        ChangedAt = o.ShippedAt ?? createdAt.AddDays(1)
                    });
                }

                if (status >= OrderStatus.Delivered)
                {
                    o.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        OrderId = orderId,
                        FromStatus = OrderStatus.Shipped,
                        ToStatus = OrderStatus.Delivered,
                        Note = "Both swap packages delivered.",
                        ChangedByUserId = proposer.Id,
                        ChangedAt = o.DeliveredAt ?? createdAt.AddDays(2)
                    });
                }

                if (status == OrderStatus.Completed)
                {
                    o.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        OrderId = orderId,
                        FromStatus = OrderStatus.Delivered,
                        ToStatus = OrderStatus.Completed,
                        Note = "Both parties confirmed receipt of items. Swap successfully completed.",
                        ChangedByUserId = owner.Id,
                        ChangedAt = o.CompletedAt ?? createdAt.AddDays(3)
                    });
                }

                return o;
            }

            // --- 6.1 Sale Orders in Every Status ---
            // 1. Pending
            var oSalePending = CreateSaleOrder("ORD-20261122-S001", OrderStatus.Pending, PaymentMethod.CashOnDelivery, PaymentStatus.Unpaid,
                listings[0], u3, defaultAddresses[u3.Id], u1, -1);
            orders.Add(oSalePending);

            // 2. Confirmed
            var oSaleConfirmed = CreateSaleOrder("ORD-20261121-S002", OrderStatus.Confirmed, PaymentMethod.OnlineSimulated, PaymentStatus.Paid,
                listings[11], u4, defaultAddresses[u4.Id], u2, -2);
            orders.Add(oSaleConfirmed);

            // 3. Shipped
            var oSaleShipped = CreateSaleOrder("ORD-20261120-S003", OrderStatus.Shipped, PaymentMethod.CashOnDelivery, PaymentStatus.Unpaid,
                listings[1], u5, defaultAddresses[u5.Id], u1, -3, "Bosta", "BST-CAI-849102", -18);
            orders.Add(oSaleShipped);

            // 4. Delivered
            var oSaleDelivered = CreateSaleOrder("ORD-20261119-S004", OrderStatus.Delivered, PaymentMethod.CashOnDelivery, PaymentStatus.Unpaid,
                listings[12], u6, defaultAddresses[u6.Id], u2, -4, "Aramex", "ARX-EGY-391028", -48, -4);
            orders.Add(oSaleDelivered);

            // 5. Cancelled
            var oSaleCancelled = CreateSaleOrder("ORD-20261118-S005", OrderStatus.Cancelled, PaymentMethod.CashOnDelivery, PaymentStatus.Unpaid,
                listings[2], u7, defaultAddresses[u7.Id], u1, -5, null, null, null, null, null, "Buyer decided to cancel due to travel schedule.", u7.Id);
            orders.Add(oSaleCancelled);

            // 6-12: Completed Sale Orders (used for ratings and reviews)
            var oSaleComp1 = CreateSaleOrder("ORD-20261115-S006", OrderStatus.Completed, PaymentMethod.OnlineSimulated, PaymentStatus.Paid,
                listings[3], u3, defaultAddresses[u3.Id], u1, -8, "Mylerz", "MYL-CAI-201948", -160, -120, -100);
            orders.Add(oSaleComp1);

            var oSaleComp2 = CreateSaleOrder("ORD-20261114-S007", OrderStatus.Completed, PaymentMethod.OnlineSimulated, PaymentStatus.Paid,
                listings[4], u4, defaultAddresses[u4.Id], u1, -9, "Bosta", "BST-CAI-110293", -180, -140, -120);
            orders.Add(oSaleComp2);

            var oSaleComp3 = CreateSaleOrder("ORD-20261113-S008", OrderStatus.Completed, PaymentMethod.OnlineSimulated, PaymentStatus.Paid,
                listings[13], u5, defaultAddresses[u5.Id], u2, -10, "Aramex", "ARX-GIZ-440192", -200, -160, -140);
            orders.Add(oSaleComp3);

            var oSaleComp4 = CreateSaleOrder("ORD-20261112-S009", OrderStatus.Completed, PaymentMethod.OnlineSimulated, PaymentStatus.Paid,
                listings[14], u6, defaultAddresses[u6.Id], u2, -11, "Mylerz", "MYL-GIZ-550192", -220, -180, -160);
            orders.Add(oSaleComp4);

            var oSaleComp5 = CreateSaleOrder("ORD-20261111-S010", OrderStatus.Completed, PaymentMethod.OnlineSimulated, PaymentStatus.Paid,
                listings[5], u7, defaultAddresses[u7.Id], u1, -12, "Bosta", "BST-CAI-660193", -240, -200, -180);
            orders.Add(oSaleComp5);

            var oSaleComp6 = CreateSaleOrder("ORD-20261110-S011", OrderStatus.Completed, PaymentMethod.OnlineSimulated, PaymentStatus.Paid,
                listings[15], u8, defaultAddresses[u8.Id], u2, -13, "Aramex", "ARX-GIZ-770194", -260, -220, -200);
            orders.Add(oSaleComp6);

            var oSaleComp7 = CreateSaleOrder("ORD-20261109-S012", OrderStatus.Completed, PaymentMethod.OnlineSimulated, PaymentStatus.Paid,
                listings[6], u9, defaultAddresses[u9.Id], u1, -14, "Mylerz", "MYL-CAI-880195", -280, -240, -220);
            orders.Add(oSaleComp7);

            // --- 6.2 Swap Orders (3 statuses: AwaitingConfirmation, Shipped, Completed) ---
            // Swap Order 1: AwaitingConfirmation (Proposal 1)
            var oSwapAwaiting = CreateSwapOrder("ORD-20261120-W001", OrderStatus.AwaitingConfirmation,
                proposals[1], listings[8], listings[24], u1, defaultAddresses[u1.Id], u4, defaultAddresses[u4.Id], -3);
            orders.Add(oSwapAwaiting);

            // Swap Order 2: Shipped (Proposal 2)
            var oSwapShipped = CreateSwapOrder("ORD-20261119-W002", OrderStatus.Shipped,
                proposals[2], listings[16], listings[26], u2, defaultAddresses[u2.Id], u5, defaultAddresses[u5.Id], -4,
                "Bosta", "BST-SWP-552019", -24);
            orders.Add(oSwapShipped);

            // Swap Order 3: Completed (Proposal 3)
            var oSwapCompleted = CreateSwapOrder("ORD-20261113-W003", OrderStatus.Completed,
                proposals[3], listings[17], listings[28], u2, defaultAddresses[u2.Id], u6, defaultAddresses[u6.Id], -10,
                "Aramex", "ARX-SWP-772910", -190, -150, -130);
            orders.Add(oSwapCompleted);

            await _context.Orders.AddRangeAsync(orders);
            await _context.SaveChangesAsync();
            _logger?.LogInformation("Seeded 15 orders (12 sale, 3 swap) with item snapshots and status histories.");

            // 7. Reviews (15 reviews on Completed orders, ratings 3 to 5, one review per reviewer per order)
            var reviews = new List<Review>
            {
                // Order 6 (oSaleComp1): Dell UltraSharp 27 Monitor
                new() { Id = Guid.NewGuid(), OrderId = oSaleComp1.Id, ReviewerId = u3.Id, ReviewedUserId = u1.Id, Rating = 5, Comment = "Monitor arrived in mint condition with original packaging. Fantastic seller!", CreatedAt = DateTime.UtcNow.AddDays(-4) },
                new() { Id = Guid.NewGuid(), OrderId = oSaleComp1.Id, ReviewerId = u1.Id, ReviewedUserId = u3.Id, Rating = 5, Comment = "Fast payment and very pleasant buyer to deal with. Highly recommended.", CreatedAt = DateTime.UtcNow.AddDays(-4) },

                // Order 7 (oSaleComp2): Garmin Forerunner 255
                new() { Id = Guid.NewGuid(), OrderId = oSaleComp2.Id, ReviewerId = u4.Id, ReviewedUserId = u1.Id, Rating = 5, Comment = "Great communication, item was even better than described.", CreatedAt = DateTime.UtcNow.AddDays(-5) },
                new() { Id = Guid.NewGuid(), OrderId = oSaleComp2.Id, ReviewerId = u1.Id, ReviewedUserId = u4.Id, Rating = 5, Comment = "Smooth transaction, reliable buyer.", CreatedAt = DateTime.UtcNow.AddDays(-5) },

                // Order 8 (oSaleComp3): DJI Mini 2 Drone
                new() { Id = Guid.NewGuid(), OrderId = oSaleComp3.Id, ReviewerId = u5.Id, ReviewedUserId = u2.Id, Rating = 5, Comment = "Awesome drone, comes with all accessories. Very happy!", CreatedAt = DateTime.UtcNow.AddDays(-6) },
                new() { Id = Guid.NewGuid(), OrderId = oSaleComp3.Id, ReviewerId = u2.Id, ReviewedUserId = u5.Id, Rating = 4, Comment = "Prompt payment, smooth pickup and delivery.", CreatedAt = DateTime.UtcNow.AddDays(-6) },

                // Order 9 (oSaleComp4): Garmin Dash Cam
                new() { Id = Guid.NewGuid(), OrderId = oSaleComp4.Id, ReviewerId = u6.Id, ReviewedUserId = u2.Id, Rating = 5, Comment = "Excellent seller, packaged with great care.", CreatedAt = DateTime.UtcNow.AddDays(-7) },
                new() { Id = Guid.NewGuid(), OrderId = oSaleComp4.Id, ReviewerId = u2.Id, ReviewedUserId = u6.Id, Rating = 5, Comment = "Great buyer, hassle-free deal.", CreatedAt = DateTime.UtcNow.AddDays(-7) },

                // Order 10 (oSaleComp5): Clean Code Books
                new() { Id = Guid.NewGuid(), OrderId = oSaleComp5.Id, ReviewerId = u7.Id, ReviewedUserId = u1.Id, Rating = 4, Comment = "Books in very good shape. Delivered fast.", CreatedAt = DateTime.UtcNow.AddDays(-8) },
                new() { Id = Guid.NewGuid(), OrderId = oSaleComp5.Id, ReviewerId = u1.Id, ReviewedUserId = u7.Id, Rating = 5, Comment = "Quick confirmation upon receipt. Thanks!", CreatedAt = DateTime.UtcNow.AddDays(-8) },

                // Order 11 (oSaleComp6): Ray-Ban Sunglasses
                new() { Id = Guid.NewGuid(), OrderId = oSaleComp6.Id, ReviewerId = u8.Id, ReviewedUserId = u2.Id, Rating = 5, Comment = "Authentic sunglasses in pristine condition!", CreatedAt = DateTime.UtcNow.AddDays(-9) },
                new() { Id = Guid.NewGuid(), OrderId = oSaleComp6.Id, ReviewerId = u2.Id, ReviewedUserId = u8.Id, Rating = 4, Comment = "Good buyer, timely response.", CreatedAt = DateTime.UtcNow.AddDays(-9) },

                // Order 12 (oSaleComp7): Nintendo Switch OLED
                new() { Id = Guid.NewGuid(), OrderId = oSaleComp7.Id, ReviewerId = u9.Id, ReviewedUserId = u1.Id, Rating = 5, Comment = "Everything tested and works 100%. Trusted seller.", CreatedAt = DateTime.UtcNow.AddDays(-10) },

                // Swap Order 3 (oSwapCompleted): PS5 DualSense for Decathlon MTB
                new() { Id = Guid.NewGuid(), OrderId = oSwapCompleted.Id, ReviewerId = u6.Id, ReviewedUserId = u2.Id, Rating = 5, Comment = "DualSense controller was in brand new condition, excellent swap!", CreatedAt = DateTime.UtcNow.AddDays(-5) },
                new() { Id = Guid.NewGuid(), OrderId = oSwapCompleted.Id, ReviewerId = u2.Id, ReviewedUserId = u6.Id, Rating = 5, Comment = "Mountain bike exactly as pictured, super smooth swap experience.", CreatedAt = DateTime.UtcNow.AddDays(-5) }
            };

            await _context.Reviews.AddRangeAsync(reviews);
            await _context.SaveChangesAsync();
            _logger?.LogInformation("Seeded 15 reviews on Completed orders with average ratings calculated for demo1 and demo2.");

            // 8. Notifications (read and unread across users)
            var notifications = new List<Notification>
            {
                // User 1
                new() { Id = Guid.NewGuid(), UserId = u1.Id, Type = NotificationType.ProposalReceived, Title = "New Swap Proposal", Message = "Youssef Hassan offered Bowflex Dumbbells for your Yamaha Pacifica Guitar.", IsRead = false, RelatedEntityType = "SwapProposal", RelatedEntityId = proposals[0].Id, CreatedAt = DateTime.UtcNow.AddHours(-12) },
                new() { Id = Guid.NewGuid(), UserId = u1.Id, Type = NotificationType.ReviewReceived, Title = "New Review Received", Message = "You received a 5-star review from Youssef Hassan for order #ORD-20261115-S006.", IsRead = false, RelatedEntityType = "Order", RelatedEntityId = oSaleComp1.Id, CreatedAt = DateTime.UtcNow.AddDays(-4) },
                new() { Id = Guid.NewGuid(), UserId = u1.Id, Type = NotificationType.OrderPlaced, Title = "New Order Placed", Message = "Youssef Hassan placed order #ORD-20261122-S001 for Keychron K2 Keyboard.", IsRead = true, RelatedEntityType = "Sale", RelatedEntityId = oSalePending.Id, CreatedAt = DateTime.UtcNow.AddDays(-1) },
                new() { Id = Guid.NewGuid(), UserId = u1.Id, Type = NotificationType.OrderShipped, Title = "Order Shipped", Message = "Order #ORD-20261120-S003 has been picked up by Bosta courier.", IsRead = true, RelatedEntityType = "Sale", RelatedEntityId = oSaleShipped.Id, CreatedAt = DateTime.UtcNow.AddHours(-18) },

                // User 2
                new() { Id = Guid.NewGuid(), UserId = u2.Id, Type = NotificationType.ReviewReceived, Title = "New Review Received", Message = "You received a 5-star review from Layla Mostafa for swap order #ORD-20261113-W003.", IsRead = false, RelatedEntityType = "Order", RelatedEntityId = oSwapCompleted.Id, CreatedAt = DateTime.UtcNow.AddDays(-5) },
                new() { Id = Guid.NewGuid(), UserId = u2.Id, Type = NotificationType.SwapDetailsConfirmed, Title = "Swap Details Confirmed", Message = "Tarek Mahmoud confirmed their delivery address for swap order #ORD-20261119-W002.", IsRead = true, RelatedEntityType = "SwapOrder", RelatedEntityId = oSwapShipped.Id, CreatedAt = DateTime.UtcNow.AddDays(-3) },
                new() { Id = Guid.NewGuid(), UserId = u2.Id, Type = NotificationType.OrderDelivered, Title = "Package Delivered", Message = "Order #ORD-20261119-S004 has arrived at buyer's destination.", IsRead = true, RelatedEntityType = "Sale", RelatedEntityId = oSaleDelivered.Id, CreatedAt = DateTime.UtcNow.AddHours(-4) },

                // User 3
                new() { Id = Guid.NewGuid(), UserId = u3.Id, Type = NotificationType.OrderCompleted, Title = "Order Completed", Message = "Order #ORD-20261115-S006 is marked completed. Thank you for using SwapIt!", IsRead = true, RelatedEntityType = "Sale", RelatedEntityId = oSaleComp1.Id, CreatedAt = DateTime.UtcNow.AddDays(-4) },
                new() { Id = Guid.NewGuid(), UserId = u3.Id, Type = NotificationType.OrderConfirmed, Title = "Order Confirmed", Message = "Seller confirmed order #ORD-20261115-S006.", IsRead = true, RelatedEntityType = "Sale", RelatedEntityId = oSaleComp1.Id, CreatedAt = DateTime.UtcNow.AddDays(-7) },

                // User 4
                new() { Id = Guid.NewGuid(), UserId = u4.Id, Type = NotificationType.ProposalAccepted, Title = "Swap Proposal Accepted!", Message = "Omar Farooq accepted your swap proposal for Trek Domane Road Bike.", IsRead = false, RelatedEntityType = "SwapProposal", RelatedEntityId = proposals[1].Id, CreatedAt = DateTime.UtcNow.AddDays(-3) },
                new() { Id = Guid.NewGuid(), UserId = u4.Id, Type = NotificationType.OrderConfirmed, Title = "Order Confirmed", Message = "Nour El-Din confirmed order #ORD-20261121-S002.", IsRead = false, RelatedEntityType = "Sale", RelatedEntityId = oSaleConfirmed.Id, CreatedAt = DateTime.UtcNow.AddDays(-1) },

                // User 5
                new() { Id = Guid.NewGuid(), UserId = u5.Id, Type = NotificationType.OrderShipped, Title = "Your Order is on the Way", Message = "Order #ORD-20261120-S003 shipped via Bosta with tracking BST-CAI-849102.", IsRead = false, RelatedEntityType = "Sale", RelatedEntityId = oSaleShipped.Id, CreatedAt = DateTime.UtcNow.AddHours(-18) },

                // User 6
                new() { Id = Guid.NewGuid(), UserId = u6.Id, Type = NotificationType.OrderDelivered, Title = "Order Delivered", Message = "Order #ORD-20261119-S004 delivered via Aramex. Please confirm receipt.", IsRead = false, RelatedEntityType = "Sale", RelatedEntityId = oSaleDelivered.Id, CreatedAt = DateTime.UtcNow.AddHours(-3) }
            };

            await _context.Notifications.AddRangeAsync(notifications);
            await _context.SaveChangesAsync();
            _logger?.LogInformation("Seeded notifications for demo users.");

            // 9. Favorites
            var favorites = new List<Favorite>
            {
                new() { UserId = u1.Id, ListingId = listings[19].Id, CreatedAt = DateTime.UtcNow.AddDays(-5) },
                new() { UserId = u1.Id, ListingId = listings[23].Id, CreatedAt = DateTime.UtcNow.AddDays(-4) },
                new() { UserId = u1.Id, ListingId = listings[29].Id, CreatedAt = DateTime.UtcNow.AddDays(-3) },

                new() { UserId = u2.Id, ListingId = listings[8].Id, CreatedAt = DateTime.UtcNow.AddDays(-6) },
                new() { UserId = u2.Id, ListingId = listings[27].Id, CreatedAt = DateTime.UtcNow.AddDays(-4) },
                new() { UserId = u2.Id, ListingId = listings[35].Id, CreatedAt = DateTime.UtcNow.AddDays(-2) },

                new() { UserId = u3.Id, ListingId = listings[7].Id, CreatedAt = DateTime.UtcNow.AddDays(-3) },
                new() { UserId = u3.Id, ListingId = listings[10].Id, CreatedAt = DateTime.UtcNow.AddDays(-2) },

                new() { UserId = u4.Id, ListingId = listings[9].Id, CreatedAt = DateTime.UtcNow.AddDays(-4) },
                new() { UserId = u4.Id, ListingId = listings[20].Id, CreatedAt = DateTime.UtcNow.AddDays(-1) },

                new() { UserId = u5.Id, ListingId = listings[1].Id, CreatedAt = DateTime.UtcNow.AddDays(-5) },
                new() { UserId = u5.Id, ListingId = listings[30].Id, CreatedAt = DateTime.UtcNow.AddDays(-2) },

                new() { UserId = u6.Id, ListingId = listings[29].Id, CreatedAt = DateTime.UtcNow.AddDays(-3) },
                new() { UserId = u7.Id, ListingId = listings[31].Id, CreatedAt = DateTime.UtcNow.AddDays(-2) }
            };

            await _context.Favorites.AddRangeAsync(favorites);
            await _context.SaveChangesAsync();
            _logger?.LogInformation("Seeded favorites.");

            // 10. Reports (3 reports: Open, Reviewed, Dismissed) & Audit Logs
            var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
            var adminUserId = adminUsers.FirstOrDefault()?.Id ?? u1.Id;

            var r1 = new Report
            {
                Id = Guid.NewGuid(),
                ReporterId = u3.Id,
                TargetType = ReportTargetType.Listing,
                TargetId = listings[31].Id, // Massimo Dutti Wool Suit
                Reason = "Suspected counterfeit brand or misleading photos.",
                Description = "Listing images seem generic stock photos; seller has not responded to inquiries about the inner tag.",
                Status = ReportStatus.Open,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            };

            var r2 = new Report
            {
                Id = Guid.NewGuid(),
                ReporterId = u4.Id,
                TargetType = ReportTargetType.User,
                TargetId = u8.Id,
                Reason = "Unresponsive seller during swap negotiations.",
                Description = "Agreed on terms in chat but failed to confirm delivery address for several days.",
                Status = ReportStatus.Reviewed,
                ReviewedByUserId = adminUserId,
                ReviewedAt = DateTime.UtcNow.AddDays(-2),
                AdminNote = "Contacted user; reminder sent regarding platform response guidelines.",
                CreatedAt = DateTime.UtcNow.AddDays(-4)
            };

            var r3 = new Report
            {
                Id = Guid.NewGuid(),
                ReporterId = u5.Id,
                TargetType = ReportTargetType.Order,
                TargetId = oSaleDelivered.Id,
                Reason = "Courier transit time longer than expected.",
                Description = "Shipment took 4 days instead of the estimated 2 days.",
                Status = ReportStatus.Dismissed,
                ReviewedByUserId = adminUserId,
                ReviewedAt = DateTime.UtcNow.AddDays(-1),
                AdminNote = "Dismissed: courier faced route delays due to regional weather; item delivered in good condition.",
                CreatedAt = DateTime.UtcNow.AddDays(-3)
            };

            await _context.Reports.AddRangeAsync(r1, r2, r3);

            // Audit Logs
            var auditLogs = new List<AuditLog>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    AdminUserId = adminUserId,
                    Action = "Settings_Update",
                    EntityType = "FeeSettings",
                    EntityId = "1",
                    OldValue = "SwapFee: 25.00, Commission: 4.00%, Shipping: 40.00",
                    NewValue = "SwapFee: 30.00, Commission: 5.00%, Shipping: 50.00",
                    Reason = "Annual platform fee update reflecting shipping inflation.",
                    CreatedAt = DateTime.UtcNow.AddDays(-14)
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    AdminUserId = adminUserId,
                    Action = "Report_Reviewed",
                    EntityType = "Report",
                    EntityId = r2.Id.ToString(),
                    OldValue = "Status: Open",
                    NewValue = "Status: Reviewed",
                    Reason = "Moderation review completed with seller notice.",
                    CreatedAt = DateTime.UtcNow.AddDays(-2)
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    AdminUserId = adminUserId,
                    Action = "Report_Dismissed",
                    EntityType = "Report",
                    EntityId = r3.Id.ToString(),
                    OldValue = "Status: Open",
                    NewValue = "Status: Dismissed",
                    Reason = "Non-actionable courier transit complaint.",
                    CreatedAt = DateTime.UtcNow.AddDays(-1)
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    AdminUserId = adminUserId,
                    Action = "Order_Cancelled",
                    EntityType = "Order",
                    EntityId = oSaleCancelled.Id.ToString(),
                    OldValue = "Status: Pending",
                    NewValue = "Status: Cancelled",
                    Reason = "Order cancelled by buyer prior to dispatch.",
                    CreatedAt = DateTime.UtcNow.AddDays(-5)
                }
            };

            await _context.AuditLogs.AddRangeAsync(auditLogs);
            await _context.SaveChangesAsync();

            await EnsureWalletsForAllUsersAsync();

            _logger?.LogInformation("Successfully completed development demo dataset seeding.");
        }

        private async Task EnsureWalletsForAllUsersAsync()
        {
            var userIdsWithoutWallet = await _context.Users
                .Where(u => !_context.Wallets.Any(w => w.UserId == u.Id))
                .Select(u => u.Id)
                .ToListAsync();

            if (!userIdsWithoutWallet.Any())
                return;

            var now = DateTime.UtcNow;
            foreach (var userId in userIdsWithoutWallet)
            {
                await _context.Wallets.AddAsync(new Wallet
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Balance = 0m,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }

            await _context.SaveChangesAsync();
            _logger?.LogInformation("Initialized {Count} zero-balance wallet(s) for existing users.", userIdsWithoutWallet.Count);
        }
    }
}
