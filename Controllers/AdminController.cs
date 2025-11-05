using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models;
using System.ComponentModel.DataAnnotations;

namespace Sybil_MargretERP.Controllers
{
    [Authorize(Roles = "SuperAdmin")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminController> _logger;

        public AdminController(
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            ApplicationDbContext context,
            ILogger<AdminController> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _logger = logger;
        }

        // GET: Admin/UserRoles
        public async Task<IActionResult> UserRoles()
        {
            try
            {
                var users = await _userManager.Users
                    .Where(u => u.IsActive) // Only show active users
                    .OrderBy(u => u.FirstName)
                    .ThenBy(u => u.LastName)
                    .ToListAsync();

                var allRoles = await _roleManager.Roles
                    .OrderBy(r => r.SystemModule)
                    .ThenBy(r => r.Name)
                    .ToListAsync();

                var viewModel = new List<UserRoleViewModel>();

                foreach (var user in users)
                {
                    var userRoles = await _userManager.GetRolesAsync(user);

                    viewModel.Add(new UserRoleViewModel
                    {
                        UserId = user.Id,
                        UserName = user.UserName,
                        Email = user.Email,
                        FullName = $"{user.FirstName} {user.LastName}",
                        IsActive = user.IsActive,
                        SelectedRoles = userRoles.ToList(),
                        AvailableRoles = allRoles.Select(r => new RoleSelection
                        {
                            RoleId = r.Id,
                            RoleName = r.Name,
                            SystemModule = r.SystemModule,
                            Description = r.Description,
                            IsSelected = userRoles.Contains(r.Name)
                        }).ToList()
                    });
                }

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading user roles page");
                TempData["Error"] = "An error occurred while loading user roles.";
                return RedirectToAction("Index", "Home");
            }
        }

        // POST: Admin/UpdateUserRoles
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUserRoles(string userId, List<string> selectedRoles)
        {
            if (string.IsNullOrEmpty(userId))
            {
                TempData["Error"] = "User ID is required.";
                return RedirectToAction("UserRoles");
            }

            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    TempData["Error"] = "User not found.";
                    return RedirectToAction("UserRoles");
                }

                // Prevent admin from removing their own SuperAdmin role
                var currentUser = await _userManager.GetUserAsync(User);
                if (user.Id == currentUser?.Id && selectedRoles != null && !selectedRoles.Contains("SuperAdmin"))
                {
                    TempData["Error"] = "You cannot remove your own SuperAdmin role.";
                    return RedirectToAction("UserRoles");
                }

                var currentRoles = await _userManager.GetRolesAsync(user);

                // Calculate roles to remove and add
                var rolesToRemove = currentRoles.Except(selectedRoles ?? new List<string>()).ToList();
                var rolesToAdd = (selectedRoles ?? new List<string>()).Except(currentRoles).ToList();

                if (rolesToRemove.Any())
                {
                    var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
                    if (!removeResult.Succeeded)
                    {
                        _logger.LogWarning("Failed to remove roles from user {UserId}: {Errors}",
                            userId, string.Join(", ", removeResult.Errors.Select(e => e.Description)));
                        TempData["Error"] = "Failed to remove some roles.";
                        return RedirectToAction("UserRoles");
                    }
                }

                if (rolesToAdd.Any())
                {
                    var addResult = await _userManager.AddToRolesAsync(user, rolesToAdd);
                    if (!addResult.Succeeded)
                    {
                        _logger.LogWarning("Failed to add roles to user {UserId}: {Errors}",
                            userId, string.Join(", ", addResult.Errors.Select(e => e.Description)));
                        TempData["Error"] = "Failed to add some roles.";
                        return RedirectToAction("UserRoles");
                    }
                }

                // Update system access based on roles
                await UpdateSystemAccessFromRoles(user);

                _logger.LogInformation("User {UserId} roles updated by {AdminUser}", userId, currentUser?.UserName);
                TempData["Success"] = "User roles updated successfully.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating roles for user {UserId}", userId);
                TempData["Error"] = "An error occurred while updating user roles.";
            }

            return RedirectToAction("UserRoles");
        }

        // GET: Admin/SystemAccess
        public async Task<IActionResult> SystemAccess()
        {
            try
            {
                var users = await _userManager.Users
                    .Where(u => u.IsActive)
                    .OrderBy(u => u.FirstName)
                    .ThenBy(u => u.LastName)
                    .ToListAsync();

                var systems = new[]
                {
                    new { Module = "ATS", Name = "Application Tracking System" },
                    new { Module = "HRMS", Name = "Human Resource Management System" },
                    new { Module = "CRMS", Name = "Customer Relationship Management System" },
                    new { Module = "Books", Name = "Accounting System" },
                    new { Module = "AMS", Name = "Assets Management System" }
                };

                var viewModel = new List<SystemAccessViewModel>();

                foreach (var user in users)
                {
                    var userAccess = await _context.UserSystemAccesses
                        .Where(usa => usa.UserId == user.Id)
                        .ToDictionaryAsync(usa => usa.SystemModule);

                    var systemAccesses = systems.Select(s => new SystemAccess
                    {
                        SystemModule = s.Module,
                        SystemName = s.Name,
                        HasAccess = userAccess.ContainsKey(s.Module) && userAccess[s.Module].HasAccess,
                        AccessId = userAccess.ContainsKey(s.Module) ? userAccess[s.Module].Id : 0
                    }).ToList();

                    viewModel.Add(new SystemAccessViewModel
                    {
                        UserId = user.Id,
                        UserName = user.UserName,
                        FullName = $"{user.FirstName} {user.LastName}",
                        Email = user.Email,
                        SystemAccesses = systemAccesses
                    });
                }

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading system access page");
                TempData["Error"] = "An error occurred while loading system access.";
                return RedirectToAction("Index", "Home");
            }
        }

        // POST: Admin/UpdateSystemAccess
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSystemAccess(string userId, Dictionary<string, bool> systemAccess)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { success = false, message = "User ID is required." });
            }

            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return Json(new { success = false, message = "User not found." });
                }

                var currentUser = await _userManager.GetUserAsync(User);
                var existingAccess = await _context.UserSystemAccesses
                    .Where(usa => usa.UserId == userId)
                    .ToDictionaryAsync(usa => usa.SystemModule);

                foreach (var (systemModule, hasAccess) in systemAccess)
                {
                    if (existingAccess.ContainsKey(systemModule))
                    {
                        // Update existing access
                        var access = existingAccess[systemModule];
                        access.HasAccess = hasAccess;
                        access.AccessGrantedAt = hasAccess ? DateTime.UtcNow : access.AccessGrantedAt;
                        access.GrantedBy = currentUser?.UserName ?? "System";
                        _context.UserSystemAccesses.Update(access);
                    }
                    else if (hasAccess)
                    {
                        // Create new access
                        _context.UserSystemAccesses.Add(new UserSystemAccess
                        {
                            UserId = userId,
                            SystemModule = systemModule,
                            HasAccess = true,
                            AccessGrantedAt = DateTime.UtcNow,
                            GrantedBy = currentUser?.UserName ?? "System"
                        });
                    }
                }

                await _context.SaveChangesAsync();
                _logger.LogInformation("System access updated for user {UserId} by {AdminUser}", userId, currentUser?.UserName);

                return Json(new { success = true, message = "System access updated successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating system access for user {UserId}", userId);
                return Json(new { success = false, message = "An error occurred while updating system access." });
            }
        }

        // GET: Admin/CreateUser
        public IActionResult CreateUser()
        {
            return View();
        }

        // POST: Admin/CreateUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(CreateUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    PhoneNumber = model.PhoneNumber,
                    IsActive = true,
                    EmailConfirmed = true // Auto-confirm for admin-created users
                };

                var result = await _userManager.CreateAsync(user, model.Password);
                if (result.Succeeded)
                {
                    _logger.LogInformation("User {Email} created by admin", model.Email);
                    TempData["Success"] = $"User {model.Email} created successfully.";
                    return RedirectToAction("UserRoles");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating user {Email}", model.Email);
                ModelState.AddModelError(string.Empty, "An error occurred while creating the user.");
            }

            return View(model);
        }

        // POST: Admin/ToggleUserStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserStatus(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { success = false, message = "User ID is required." });
            }

            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return Json(new { success = false, message = "User not found." });
                }

                // Prevent admin from deactivating themselves
                var currentUser = await _userManager.GetUserAsync(User);
                if (user.Id == currentUser?.Id)
                {
                    return Json(new { success = false, message = "You cannot deactivate your own account." });
                }

                user.IsActive = !user.IsActive;
                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    var status = user.IsActive ? "activated" : "deactivated";
                    _logger.LogInformation("User {UserId} {Status} by {AdminUser}", userId, status, currentUser?.UserName);
                    return Json(new { success = true, message = $"User {status} successfully.", isActive = user.IsActive });
                }

                return Json(new { success = false, message = "Failed to update user status." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling user status for {UserId}", userId);
                return Json(new { success = false, message = "An error occurred while updating user status." });
            }
        }

        // GET: Admin/UserDetails/{id}
        public async Task<IActionResult> UserDetails(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            try
            {
                var user = await _userManager.Users
                    .Include(u => u.SystemAccesses)
                    .FirstOrDefaultAsync(u => u.Id == id);

                if (user == null)
                {
                    return NotFound();
                }

                var userRoles = await _userManager.GetRolesAsync(user);
                var userAccess = await _context.UserSystemAccesses
                    .Where(usa => usa.UserId == id)
                    .ToListAsync();

                var viewModel = new UserDetailsViewModel
                {
                    UserId = user.Id,
                    UserName = user.UserName,
                    Email = user.Email,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    PhoneNumber = user.PhoneNumber,
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt,
                    Roles = userRoles.ToList(),
                    SystemAccesses = userAccess
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading user details for {UserId}", id);
                TempData["Error"] = "An error occurred while loading user details.";
                return RedirectToAction("UserRoles");
            }
        }

        /// <summary>
        /// Updates system access based on user's roles
        /// </summary>
        private async Task UpdateSystemAccessFromRoles(ApplicationUser user)
        {
            var userRoles = await _userManager.GetRolesAsync(user);
            var roleModules = await _roleManager.Roles
                .Where(r => userRoles.Contains(r.Name))
                .Select(r => r.SystemModule)
                .Distinct()
                .ToListAsync();

            var currentAccess = await _context.UserSystemAccesses
                .Where(usa => usa.UserId == user.Id)
                .ToListAsync();

            var currentUser = await _userManager.GetUserAsync(User);

            // Remove access for modules where user doesn't have roles
            var modulesToRemove = currentAccess
                .Where(ca => !roleModules.Contains(ca.SystemModule) && ca.SystemModule != "ALL")
                .ToList();

            if (modulesToRemove.Any())
            {
                _context.UserSystemAccesses.RemoveRange(modulesToRemove);
            }

            // Add access for modules where user has roles
            foreach (var module in roleModules.Where(m => m != "ALL"))
            {
                if (!currentAccess.Any(ca => ca.SystemModule == module))
                {
                    _context.UserSystemAccesses.Add(new UserSystemAccess
                    {
                        UserId = user.Id,
                        SystemModule = module,
                        HasAccess = true,
                        AccessGrantedAt = DateTime.UtcNow,
                        GrantedBy = currentUser?.UserName ?? "System"
                    });
                }
            }

            await _context.SaveChangesAsync();
        }
    }

    // Additional View Models
   
}