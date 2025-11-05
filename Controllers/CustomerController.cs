using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.Elfie.Serialization;
using Sybil_MargretERP.Models;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

namespace Sybil_MargretERP.Controllers
{
    public class CustomerController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly UserManager<ApplicationUser> _userManager;

        public CustomerController(ILogger<HomeController> logger, UserManager<ApplicationUser> userManager)
        {
            _logger = logger;
            _userManager = userManager;
        }

        public IActionResult Index()
        {
            // If user is already logged in, redirect to CRM dashboard
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Dashboard", "Customer");
            }

            var model = new LandingPageViewModel
            {
                Features = GetFeatures(),
                Testimonials = GetTestimonials(),
                Stats = GetStats()
            };

            return View(model);
        }

        [Authorize]
        public IActionResult Dashboard()
        {
            return View();
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account", new { area = "Identity" });
            }

            var model = new ProfileViewModel
            {
                Username = user.UserName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account", new { area = "Identity" });
            }

            if (model.PhoneNumber != user.PhoneNumber)
            {
                user.PhoneNumber = model.PhoneNumber;
                var setPhoneResult = await _userManager.UpdateAsync(user);
                if (!setPhoneResult.Succeeded)
                {
                    foreach (var error in setPhoneResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return View(model);
                }
            }

            TempData["SuccessMessage"] = "Your profile has been updated successfully!";
            return RedirectToAction(nameof(Profile));
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Features()
        {
            return View();
        }

        public IActionResult Pricing()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        private List<Feature> GetFeatures()
        {
            return new List<Feature>
            {
                new Feature
                {
                    Icon = "fas fa-users",
                    Title = "Contact Management",
                    Description = "Organize all your customer contacts in one centralized location with advanced search and filtering capabilities.",
                    Color = "primary"
                },
                new Feature
                {
                    Icon = "fas fa-chart-line",
                    Title = "Sales Pipeline",
                    Description = "Visualize and track your deals through every stage of the sales process with customizable pipelines.",
                    Color = "success"
                },
                new Feature
                {
                    Icon = "fas fa-tasks",
                    Title = "Task Management",
                    Description = "Never miss important follow-ups with built-in task management, reminders, and calendar integration.",
                    Color = "info"
                },
                new Feature
                {
                    Icon = "fas fa-file-invoice",
                    Title = "Lead Tracking",
                    Description = "Capture, qualify, and convert leads efficiently with automated lead scoring and routing.",
                    Color = "warning"
                },
                new Feature
                {
                    Icon = "fas fa-analytics",
                    Title = "Advanced Analytics",
                    Description = "Gain valuable insights with comprehensive reports and dashboards on your sales performance.",
                    Color = "danger"
                },
                new Feature
                {
                    Icon = "fas fa-mobile-alt",
                    Title = "Mobile Ready",
                    Description = "Access your CRM anywhere, anytime with our fully responsive mobile-friendly interface.",
                    Color = "secondary"
                }
            };
        }

        private List<Testimonial> GetTestimonials()
        {
            return new List<Testimonial>
            {
                new Testimonial
                {
                    Name = "Sarah Johnson",
                    Company = "TechGrowth Inc",
                    Content = "This CRM transformed how we manage customer relationships. Our sales increased by 45% in just 3 months!",
                    Avatar = "SJ",
                    Rating = 5
                },
                new Testimonial
                {
                    Name = "Michael Chen",
                    Company = "Global Solutions",
                    Content = "The intuitive interface and powerful features helped our team collaborate better and close deals faster.",
                    Avatar = "MC",
                    Rating = 5
                },
                new Testimonial
                {
                    Name = "Emily Rodriguez",
                    Company = "StartUp Ventures",
                    Content = "As a small business, we needed an affordable solution that scales. This CRM exceeded our expectations.",
                    Avatar = "ER",
                    Rating = 4
                }
            };
        }

        private List<Stat> GetStats()
        {
            return new List<Stat>
            {
                new Stat { Icon = "fas fa-user-plus", Number = "10,000+", Label = "Happy Customers" },
                new Stat { Icon = "fas fa-chart-bar", Number = "47%", Label = "Average Revenue Growth" },
                new Stat { Icon = "fas fa-clock", Number = "2.5x", Label = "Faster Deal Closing" },
                new Stat { Icon = "fas fa-globe", Number = "15", Label = "Countries Served" }
            };
        }
    }

    // View Models
    public class DashboardViewModel
    {
        //public DashboardStats Stats { get; set; }
        public List<Activity> RecentActivities { get; set; }
        //public List<TaskItem> UpcomingTasks { get; set; }
        //public List<Lead> RecentLeads { get; set; }
        //public List<SalesData> SalesData { get; set; }
    }
    public class ProfileViewModel
    {
        [Display(Name = "Username")]
        public string Username { get; set; }

        [Required]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Phone]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; }
    }
    public class LandingPageViewModel
    {
        public List<Feature> Features { get; set; }
        public List<Testimonial> Testimonials { get; set; }
        public List<Stat> Stats { get; set; }
    }

    public class Feature
    {
        public string Icon { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Color { get; set; }
    }

    public class Testimonial
    {
        public string Name { get; set; }
        public string Company { get; set; }
        public string Content { get; set; }
        public string Avatar { get; set; }
        public int Rating { get; set; }
    }

    public class Stat
    {
        public string Icon { get; set; }
        public string Number { get; set; }
        public string Label { get; set; }
    }

    public class ErrorViewModel
    {
        public string RequestId { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
