// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Sybil_MargretERP.Models;

namespace Sybil_MargretERP.Areas.Identity.Pages.Account
{
    public class LogoutModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<LogoutModel> _logger;
        private readonly UserManager<ApplicationUser> _userManager;

        public LogoutModel(SignInManager<ApplicationUser> signInManager,
                          ILogger<LogoutModel> logger,
                          UserManager<ApplicationUser> userManager)
        {
            _signInManager = signInManager;
            _logger = logger;
            _userManager = userManager;
        }

        public async Task<IActionResult> OnPost(string returnUrl = null)
        {
            // Get user and roles before signing out
            var user = await _userManager.GetUserAsync(User);
            var isCustomer = false;
            var isAdmin = false;

            if (user != null)
            {
                var roles = await _userManager.GetRolesAsync(user);
                isCustomer = roles.Contains("Customer");
                isAdmin = roles.Contains("SuperAdmin") || roles.Any(r => r.EndsWith("_Admin"));
            }

            await _signInManager.SignOutAsync();
            _logger.LogInformation("User logged out.");

            // Redirect based on role
            if (isCustomer)
            {
                return RedirectToAction("Index", "Customer");
            }
            else if (isAdmin)
            {
                return RedirectToAction("Index", "Home");
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }
        }
    }
}
