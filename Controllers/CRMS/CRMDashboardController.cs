using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.CRMS.Core_Customer_Models;
using Sybil_MargretERP.Models.CRMS.Customer_Service___Support_Models;
using Sybil_MargretERP.Models.CRMS.Marketing_Automation_Models;
using Sybil_MargretERP.Models.CRMS.Sales_Pipeline_Models;
using Sybil_MargretERP.Models.HRMS;
using System.Linq;
using System.Threading.Tasks;

namespace Sybil_MargretERP.Controllers.CRMS
{
    public class CRMDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CRMDashboardController> _logger;

        public CRMDashboardController(ApplicationDbContext context, ILogger<CRMDashboardController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: CRMDashboard
        public async Task<IActionResult> Index()
        {
            try
            {
                var dashboardData = new CRMDashboardViewModel
                {
                    // Customer Statistics
                    TotalCustomers = await _context.Customers.CountAsync(c => c.DeletedAt == null),
                    ActiveCustomers = await _context.Customers.CountAsync(c => c.Status == CustomerStatus.Active && c.DeletedAt == null),
                    NewCustomersThisMonth = await _context.Customers
                        .CountAsync(c => c.CreatedAt.Month == DateTime.Now.Month &&
                                       c.CreatedAt.Year == DateTime.Now.Year &&
                                       c.DeletedAt == null),

                 

                    // Customer Service Statistics
                    TotalSupportTickets = await _context.SupportTickets.CountAsync(),
                    OpenSupportTickets = await _context.SupportTickets
                        .CountAsync(t => t.Status == TicketStatus.New || t.Status == TicketStatus.InProgress),
                    SLABreachesThisMonth = await _context.SupportTickets
                        .CountAsync(t => t.FirstResponseDue.HasValue &&
                                       t.FirstResponseAt.HasValue &&
                                       t.FirstResponseAt > t.FirstResponseDue &&
                                       t.CreatedAt.Month == DateTime.Now.Month &&
                                       t.CreatedAt.Year == DateTime.Now.Year),

                    // Marketing Statistics
                    ActiveCampaigns = await _context.Campaigns.CountAsync(c => c.Status == CampaignStatus.Active),
                    LeadsThisMonth = await _context.Customers
                        .CountAsync(c => c.Status == CustomerStatus.Lead &&
                                       c.CreatedAt.Month == DateTime.Now.Month &&
                                       c.CreatedAt.Year == DateTime.Now.Year &&
                                       c.DeletedAt == null)
                };

                // Recent Activities

                // Sales Pipeline by Stage
              //  dashboardData.PipelineByStage = await GetPipelineByStage();

                // Customer Satisfaction
                dashboardData.CustomerSatisfaction = await GetCustomerSatisfaction();


                return View(dashboardData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading CRM dashboard data");
                // Return empty dashboard if there's an error
                return View(new CRMDashboardViewModel());
            }
        }

        // GET: CRMDashboard/QuickStats (for AJAX updates)
     

        // GET: CRMDashboard/PipelineChart
     

        // GET: CRMDashboard/CustomerGrowth
        public async Task<JsonResult> CustomerGrowth()
        {
            var growthData = await _context.Customers
                .Where(c => c.CreatedAt >= DateTime.Now.AddMonths(-6) && c.DeletedAt == null)
                .GroupBy(c => new { c.CreatedAt.Year, c.CreatedAt.Month })
                .Select(g => new
                {
                    Period = $"{g.Key.Year}-{g.Key.Month:D2}",
                    NewCustomers = g.Count(),
                    ActiveCustomers = g.Count(c => c.Status == CustomerStatus.Active)
                })
                .OrderBy(g => g.Period)
                .ToListAsync();

            return Json(growthData);
        }

        // GET: CRMDashboard/TicketMetrics
        public async Task<JsonResult> TicketMetrics()
        {
            var metrics = await _context.SupportTickets
                .Where(t => t.CreatedAt >= DateTime.Now.AddMonths(-3))
                .GroupBy(t => new { t.CreatedAt.Year, t.CreatedAt.Month })
                .Select(g => new
                {
                    Period = $"{g.Key.Year}-{g.Key.Month:D2}",
                    TotalTickets = g.Count(),
                    ResolvedTickets = g.Count(t => t.Status == TicketStatus.Resolved || t.Status == TicketStatus.Closed),
                    AverageSatisfaction = g.Average(t => t.SatisfactionRating ?? 0)
                })
                .OrderBy(m => m.Period)
                .ToListAsync();

            return Json(metrics);
        }

      

        private async Task<CustomerSatisfactionStats> GetCustomerSatisfaction()
        {
            var ticketsWithRating = await _context.SupportTickets
                .Where(t => t.SatisfactionRating.HasValue)
                .ToListAsync();

            return new CustomerSatisfactionStats
            {
                AverageRating = ticketsWithRating.Any() ? ticketsWithRating.Average(t => t.SatisfactionRating.Value) : 0,
                TotalRatings = ticketsWithRating.Count,
                HighSatisfaction = ticketsWithRating.Count(t => t.SatisfactionRating >= 4),
                LowSatisfaction = ticketsWithRating.Count(t => t.SatisfactionRating <= 2)
            };
        }

      

        // GET: CRMDashboard/MyActivities
        public async Task<IActionResult> MyActivities()
        {
            var currentUserId = GetCurrentUserIdGuid();

            var myActivities = new MyActivitiesViewModel
            {
                // My assigned opportunities
               
                // My assigned support tickets
                MySupportTickets = await _context.SupportTickets
                    .Include(t => t.Customer)
                    .Where(t => t.AssignedTo == currentUserId &&
                               (t.Status == TicketStatus.New || t.Status == TicketStatus.InProgress))
                    .OrderByDescending(t => t.Priority)
                    .ThenByDescending(t => t.CreatedAt)
                    .Take(10)
                    .ToListAsync(),

                // My upcoming tasks (from campaigns, etc.)
                MyCampaigns = await _context.Campaigns
                    .Where(c => c.AssignedTo == currentUserId &&
                               c.Status == CampaignStatus.Active)
                    .OrderByDescending(c => c.StartDate)
                    .Take(5)
                    .ToListAsync()
            };

            return View(myActivities);
        }

        #region Helper Methods

        private Guid GetCurrentUserIdGuid()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("No user ID found in claims. Using system fallback.");
                return Guid.Empty;
            }

            if (Guid.TryParse(userId, out Guid result))
            {
                return result;
            }

            _logger.LogWarning("Invalid GUID format in user claims. Using system fallback.");
            return Guid.Empty;
        }

        private string GetCurrentUserId()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("No user ID found in claims. Using system fallback.");
                return "system";
            }

            return userId;
        }

        #endregion
    }

    #region View Models

    public class CRMDashboardViewModel
    {
        // Customer Statistics
        public int TotalCustomers { get; set; }
        public int ActiveCustomers { get; set; }
        public int NewCustomersThisMonth { get; set; }

        // Sales Pipeline Statistics
        public int TotalOpportunities { get; set; }
        public int OpenOpportunities { get; set; }
        public decimal PipelineValue { get; set; }
        public decimal WonValueThisMonth { get; set; }

        // Customer Service Statistics
        public int TotalSupportTickets { get; set; }
        public int OpenSupportTickets { get; set; }
        public int SLABreachesThisMonth { get; set; }

        // Marketing Statistics
        public int ActiveCampaigns { get; set; }
        public int LeadsThisMonth { get; set; }

        // Additional Data
        public List<CRMRecentActivity> RecentActivities { get; set; } = new List<CRMRecentActivity>();
        public List<PipelineStage> PipelineByStage { get; set; } = new List<PipelineStage>();
        public CustomerSatisfactionStats CustomerSatisfaction { get; set; } = new CustomerSatisfactionStats();
        public List<TopPerformer> TopPerformers { get; set; } = new List<TopPerformer>();
    }

    public class CRMRecentActivity
    {
        public string Type { get; set; }
        public string Description { get; set; }
        public DateTime Timestamp { get; set; }
        public string Icon { get; set; }
        public string Color { get; set; }
        public decimal? Value { get; set; }
    }

    public class PipelineStage
    {
        public SalesStage Stage { get; set; }
        public int OpportunityCount { get; set; }
        public decimal TotalValue { get; set; }
        public decimal WeightedValue { get; set; }
        public double AverageProbability { get; set; }
    }

    public class CustomerSatisfactionStats
    {
        public double AverageRating { get; set; }
        public int TotalRatings { get; set; }
        public int HighSatisfaction { get; set; }
        public int LowSatisfaction { get; set; }
        public double SatisfactionRate => TotalRatings > 0 ? (double)HighSatisfaction / TotalRatings * 100 : 0;
    }

    public class TopPerformer
    {
        public string EmployeeName { get; set; }
        public Guid EmployeeId { get; set; }
        public int DealsClosed { get; set; }
        public decimal RevenueGenerated { get; set; }
        public decimal AverageDealSize { get; set; }
    }

    public class MyActivitiesViewModel
    {
        public List<SupportTicket> MySupportTickets { get; set; } = new List<SupportTicket>();
        public List<Campaign> MyCampaigns { get; set; } = new List<Campaign>();
    }

    #endregion
}