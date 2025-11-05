using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models;
using Sybil_MargretERP.Models.CRMS.Core_Customer_Models;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// -------------------------
// Configure Database
// -------------------------
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// -------------------------
// Configure Identity
// -------------------------
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    // Password settings
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = true;
    options.Password.RequiredLength = 6;
    options.Password.RequiredUniqueChars = 1;

    // Lockout settings
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // User settings
    options.User.AllowedUserNameCharacters =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
    options.User.RequireUniqueEmail = true;

    // Sign-in settings
    options.SignIn.RequireConfirmedAccount = false;
    options.SignIn.RequireConfirmedEmail = false;
    options.SignIn.RequireConfirmedPhoneNumber = false;

})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders() 
.AddSignInManager<SignInManager<ApplicationUser>>();

// -------------------------
// Configure Authentication Cookie with Role Claims
// -------------------------
// -------------------------
// Configure Authentication Cookie with Role Claims
// -------------------------
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(30);
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
    options.SlidingExpiration = true;

    // Remove static LogoutSuccessUrl since we'll handle it dynamically
    options.LogoutPath = "/Identity/Account/Logout";

    options.Events = new CookieAuthenticationEvents
    {
        OnSigningIn = async context =>
        {
            // Ensure roles are loaded and added to claims
            var userManager = context.HttpContext.RequestServices
                .GetRequiredService<UserManager<ApplicationUser>>();

            var user = await userManager.GetUserAsync(context.Principal);
            if (user != null)
            {
                var roles = await userManager.GetRolesAsync(user);
                var claimsIdentity = context.Principal.Identity as ClaimsIdentity;

                // Add role claims
                foreach (var role in roles)
                {
                    claimsIdentity.AddClaim(new Claim(ClaimTypes.Role, role));
                }
            }
        },

        // Add dynamic logout redirect based on user role
        OnRedirectToLogout = context =>
        {
            var user = context.HttpContext.User;

            // Check user roles and redirect accordingly
            if (user.IsInRole("Customer"))
            {
                context.Response.Redirect("/Customer/Index");
            }
            else if (user.IsInRole("SuperAdmin") ||
                     user.Claims.Any(c => c.Type == ClaimTypes.Role && c.Value.EndsWith("_Admin")))
            {
                // Redirect admins to Home/Index
                context.Response.Redirect("/Home/Index");
            }
            else
            {
                // Default redirect for other users
                context.Response.Redirect("/Home/Index");
            }
            return Task.CompletedTask;
        }
    };
});

// -------------------------
// Add MVC and Razor Pages
// -------------------------
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
// Add this after builder.Services.AddRazorPages();
builder.Services.AddSingleton<IEmailSender, DummyEmailSender>();

// -------------------------
// Session support
// -------------------------
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// -------------------------
// Authorization Policies
// -------------------------
builder.Services.AddAuthorization(options =>
{
    string[] modules = { "ATS", "HRMS", "CRMS", "Books", "AMS" };

    foreach (var module in modules)
    {
        options.AddPolicy($"{module}_Access", policy =>
            policy.RequireAssertion(context =>
                context.User.IsInRole("SuperAdmin") ||
                context.User.IsInRole($"{module}_Admin") ||
                context.User.IsInRole($"{module}_User")));

        options.AddPolicy($"{module}_Admin", policy =>
            policy.RequireRole("SuperAdmin", $"{module}_Admin"));
    }

    // SuperAdmin only
    options.AddPolicy("SuperAdmin", policy =>
        policy.RequireRole("SuperAdmin"));
});

// -------------------------
// Claims Transformation Service
// -------------------------
builder.Services.AddScoped<IClaimsTransformation, RoleClaimsTransformation>();

// -------------------------
// HttpContextAccessor & Custom Services
// -------------------------
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUserService, UserService>();

// -------------------------
// Build App
// -------------------------
var app = builder.Build();

// -------------------------
// Middleware Pipeline
// -------------------------
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// -------------------------
// Routes
// -------------------------
// Routes
// -------------------------
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Redirect root based on authentication status
app.MapGet("/", async context =>
{
    if (context.User.Identity.IsAuthenticated)
    {
        // Redirect authenticated users based on role
        if (context.User.IsInRole("Customer"))
        {
            context.Response.Redirect("/Customer/Dashboard");
        }
        else
        {
            context.Response.Redirect("/Home/Index");
        }
    }
    else
    {
        context.Response.Redirect("/Identity/Account/Login");
    }
});

string[] areas = { "ATS", "HRMS", "CRMS", "Books", "AMS" };
foreach (var area in areas)
{
    app.MapAreaControllerRoute(
        name: area,
        areaName: area,
        pattern: $"{area}/{{controller=Home}}/{{action=Index}}/{{id?}}");
}

app.MapRazorPages();

// -------------------------
// Seed Database
// -------------------------
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();

        await context.Database.MigrateAsync();
        await SeedInitialData(context, userManager, roleManager);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database.");
    }
}

app.Run();

// -------------------------
// Seed Methods
// -------------------------
async Task SeedInitialData(ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    RoleManager<ApplicationRole> roleManager)
{
    await SeedRoles(roleManager);
    await SeedAdminUser(userManager, context);
    await SeedSystemAccess(userManager, context);
}

async Task SeedRoles(RoleManager<ApplicationRole> roleManager)
{
    string[] systemModules = { "ATS", "HRMS", "CRMS", "Books", "AMS" };

    // Seed Customer role
    if (!await roleManager.RoleExistsAsync("Customer"))
    {
        await roleManager.CreateAsync(new ApplicationRole
        {
            Name = "Customer",
            Description = "System Customer with access to customer portal",
            SystemModule = "Customer"
        });
    }

    // Seed Employee role
    if (!await roleManager.RoleExistsAsync("Employee"))
    {
        await roleManager.CreateAsync(new ApplicationRole
        {
            Name = "Employee",
            Description = "Company Employee with basic system access",
            SystemModule = "Employee"
        });
    }

    if (!await roleManager.RoleExistsAsync("SuperAdmin"))
    {
        await roleManager.CreateAsync(new ApplicationRole
        {
            Name = "SuperAdmin",
            Description = "System Administrator with full access to all modules",
            SystemModule = "ALL"
        });
    }

    foreach (var module in systemModules)
    {
        var adminRole = $"{module}_Admin";
        var userRole = $"{module}_User";

        if (!await roleManager.RoleExistsAsync(adminRole))
        {
            await roleManager.CreateAsync(new ApplicationRole
            {
                Name = adminRole,
                NormalizedName = adminRole.ToUpper(),
                Description = $"{module} Module Administrator",
                SystemModule = module
            });
        }

        if (!await roleManager.RoleExistsAsync(userRole))
        {
            await roleManager.CreateAsync(new ApplicationRole
            {
                Name = userRole,
                NormalizedName = userRole.ToUpper(),
                Description = $"{module} Module User",
                SystemModule = module
            });
        }
    }
}

async Task SeedAdminUser(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
{
    var adminEmail = "admin@erp.com";
    var adminUser = await userManager.FindByEmailAsync(adminEmail);

    if (adminUser == null)
    {
        adminUser = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FirstName = "System",
            LastName = "Administrator",
            EmailConfirmed = true,
            PhoneNumberConfirmed = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(adminUser, "Admin123!");
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "SuperAdmin");
            Console.WriteLine("Admin user created successfully.");
        }
        else
        {
            Console.WriteLine($"Failed to create admin user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }
    }
    else
    {
        // Ensure admin has SuperAdmin role
        var isInRole = await userManager.IsInRoleAsync(adminUser, "SuperAdmin");
        if (!isInRole)
        {
            await userManager.AddToRoleAsync(adminUser, "SuperAdmin");
            Console.WriteLine("SuperAdmin role added to existing admin user.");
        }
    }
}

async Task SeedSystemAccess(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
{
    var adminUser = await userManager.FindByEmailAsync("admin@erp.com");
    if (adminUser == null) return;

    var existingAccess = context.UserSystemAccesses.Where(x => x.UserId == adminUser.Id);
    context.UserSystemAccesses.RemoveRange(existingAccess);

    string[] systems = { "ATS", "HRMS", "CRMS", "Books", "AMS" };
    foreach (var system in systems)
    {
        context.UserSystemAccesses.Add(new UserSystemAccess
        {
            UserId = adminUser.Id,
            SystemModule = system,
            HasAccess = true,
            AccessGrantedAt = DateTime.UtcNow,
            GrantedBy = "System"
        });
    }

    await context.SaveChangesAsync();
}

async Task SeedTestCustomers()
{
    
    
        var testCustomers = new List<Customer>
        {
            new Customer
            {
                Id = Guid.NewGuid(),
                CustomerNumber = "CUST000001",
                CustomerName = "ABC Manufacturing",
                Email = "info@abcmanufacturing.co.za",
                Phone = "+27 11 123 4567",
                Status = CustomerStatus.Active,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "system"
            },
            new Customer
            {
                Id = Guid.NewGuid(),
                CustomerNumber = "CUST000002",
                CustomerName = "XYZ Distributors",
                Email = "sales@xyzdistributors.co.za",
                Phone = "+27 11 987 6543",
                Status = CustomerStatus.Active,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "system"
            },
            new Customer
            {
                Id = Guid.NewGuid(),
                CustomerNumber = "CUST000003",
                CustomerName = "Tech Solutions SA",
                Email = "admin@techsolutions.co.za",
                Phone = "+27 11 555 1234",
                Status = CustomerStatus.Prospect,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "system"
            }
        };

    
}
// -------------------------
// Claims Transformation Class
// -------------------------
public class RoleClaimsTransformation : IClaimsTransformation
{
    private readonly UserManager<ApplicationUser> _userManager;

    public RoleClaimsTransformation(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        var identity = principal.Identity as ClaimsIdentity;
        if (identity == null || !identity.IsAuthenticated)
            return principal;

        // Check if roles are already present
        var hasRoles = identity.Claims.Any(c => c.Type == ClaimTypes.Role);
        if (hasRoles)
            return principal;

        var user = await _userManager.GetUserAsync(principal);
        if (user != null)
        {
            var roles = await _userManager.GetRolesAsync(user);
            foreach (var role in roles)
            {
                identity.AddClaim(new Claim(ClaimTypes.Role, role));
            }
        }

        return principal;
    }
}

// -------------------------
// UserService
// -------------------------
public interface IUserService
{
    Task<ApplicationUser> GetCurrentUserAsync();
    Task<bool> HasSystemAccessAsync(string userId, string systemModule);
}

public class UserService : IUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;

    public UserService(IHttpContextAccessor httpContextAccessor,
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context)
    {
        _httpContextAccessor = httpContextAccessor;
        _userManager = userManager;
        _context = context;
    }

    public async Task<ApplicationUser> GetCurrentUserAsync()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user == null) return null;

        return await _userManager.GetUserAsync(user);
    }

    public async Task<bool> HasSystemAccessAsync(string userId, string systemModule)
    {
        return await _context.UserSystemAccesses
            .AnyAsync(usa => usa.UserId == userId && usa.SystemModule == systemModule && usa.HasAccess);
    }
}