using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.CRMS.Core_Customer_Models;
using Sybil_MargretERP.Models.CRMS.Marketing_Automation_Models;
using Sybil_MargretERP.Models.CRMS.Sales_Pipeline_Models;
using Sybil_MargretERP.Models.HRMS;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Sybil_MargretERP.Controllers.CRMS.Marketing_Automation
{
    public class MarketingAutomationController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MarketingAutomationController> _logger;

        public MarketingAutomationController(ApplicationDbContext context, ILogger<MarketingAutomationController> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region 1. Campaign Management

        // GET: MarketingAutomation/Campaigns
        public async Task<IActionResult> Campaigns()
        {
            var campaigns = await _context.Campaigns
                .Include(c => c.EmailCampaigns)
                .Include(c => c.CampaignChannels)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return View(campaigns);
        }

        // GET: MarketingAutomation/CampaignDetails/5
        public async Task<IActionResult> CampaignDetails(Guid id)
        {
            var campaign = await _context.Campaigns
                .Include(c => c.EmailCampaigns)
                .Include(c => c.CampaignChannels)
                .Include(c => c.AssignedToEmployee)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (campaign == null)
            {
                return NotFound();
            }

            return View(campaign);
        }

        // GET: MarketingAutomation/CreateCampaign
        public async Task<IActionResult> CreateCampaign()
        {
            await PopulateCampaignViewData();
            return View();
        }

        // POST: MarketingAutomation/CreateCampaign
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCampaign(CampaignViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var campaign = new Campaign
                    {
                        Id = Guid.NewGuid(),
                        CampaignName = model.CampaignName,
                        CampaignType = model.CampaignType,
                        Status = CampaignStatus.Planning,
                        StartDate = model.StartDate,
                        EndDate = model.EndDate,
                        BudgetAmount = model.BudgetAmount,
                        Currency = "ZAR",
                        TargetAudience = model.TargetAudience,
                        CampaignGoal = model.CampaignGoal,
                        AssignedTo = model.AssignedTo,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = GetCurrentUserId()
                    };

                    _context.Add(campaign);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Campaign created successfully!";
                    return RedirectToAction(nameof(CampaignDetails), new { id = campaign.Id });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating campaign");
                    ModelState.AddModelError("", "Error creating campaign. Please try again.");
                }
            }

            await PopulateCampaignViewData();
            return View(model);
        }

        // POST: MarketingAutomation/ActivateCampaign
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActivateCampaign(Guid campaignId)
        {
            var campaign = await _context.Campaigns.FindAsync(campaignId);
            if (campaign == null)
            {
                return NotFound();
            }

            campaign.Status = CampaignStatus.Active;
            campaign.ModifiedAt = DateTime.UtcNow; // This will now work
            campaign.ModifiedBy = GetCurrentUserId(); // This will now work

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Campaign activated successfully!";
            return RedirectToAction(nameof(CampaignDetails), new { id = campaignId });
        }

        #endregion

        #region 2. Email Marketing with POPIA Compliance

        // GET: MarketingAutomation/EmailCampaigns
        public async Task<IActionResult> EmailCampaigns()
        {
            var emailCampaigns = await _context.EmailCampaigns
                .Include(ec => ec.Campaign)
                .Include(ec => ec.Template)
                .Include(ec => ec.EmailRecipients)
                .OrderByDescending(ec => ec.CreatedAt)
                .ToListAsync();

            return View(emailCampaigns);
        }

        // GET: MarketingAutomation/CreateEmailCampaign
        public async Task<IActionResult> CreateEmailCampaign(Guid? campaignId = null)
        {
            await PopulateEmailCampaignViewData(campaignId);
            return View();
        }

        // POST: MarketingAutomation/CreateEmailCampaign
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEmailCampaign(EmailCampaignViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var emailCampaign = new EmailCampaign
                    {
                        Id = Guid.NewGuid(),
                        CampaignId = model.CampaignId,
                        TemplateId = model.TemplateId,
                        EmailSubject = model.EmailSubject,
                        SenderName = model.SenderName,
                        SenderEmail = model.SenderEmail,
                        ScheduledTime = model.ScheduledTime,
                        Status = EmailCampaignStatus.Draft,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = GetCurrentUserId()
                    };

                    _context.Add(emailCampaign);

                    // Add recipients with POPIA compliance check
                    await AddEmailRecipients(emailCampaign.Id, model.TargetSegment);

                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Email campaign created successfully!";
                    return RedirectToAction(nameof(EmailCampaignDetails), new { id = emailCampaign.Id });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating email campaign");
                    ModelState.AddModelError("", "Error creating email campaign. Please try again.");
                }
            }

            await PopulateEmailCampaignViewData(model.CampaignId);
            return View(model);
        }

        // GET: MarketingAutomation/EmailCampaignDetails/5
        public async Task<IActionResult> EmailCampaignDetails(Guid id)
        {
            var emailCampaign = await _context.EmailCampaigns
                .Include(ec => ec.Campaign)
                .Include(ec => ec.Template)
                .Include(ec => ec.EmailRecipients)
                    .ThenInclude(er => er.CustomerContact)
                .FirstOrDefaultAsync(ec => ec.Id == id);

            if (emailCampaign == null)
            {
                return NotFound();
            }

            return View(emailCampaign);
        }

        // POST: MarketingAutomation/SendEmailCampaign
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendEmailCampaign(Guid emailCampaignId)
        {
            var emailCampaign = await _context.EmailCampaigns
                .Include(ec => ec.EmailRecipients)
                .FirstOrDefaultAsync(ec => ec.Id == emailCampaignId);

            if (emailCampaign == null)
            {
                return NotFound();
            }

            emailCampaign.Status = EmailCampaignStatus.Scheduled;
            emailCampaign.ModifiedAt = DateTime.UtcNow;
            emailCampaign.ModifiedBy = GetCurrentUserId();

            // Update recipient counts
            emailCampaign.TotalRecipients = emailCampaign.EmailRecipients.Count;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Email campaign scheduled for sending!";
            return RedirectToAction(nameof(EmailCampaignDetails), new { id = emailCampaignId });
        }

        #endregion

        #region 3. Lead Management

        // GET: MarketingAutomation/Leads
        public async Task<IActionResult> Leads()
        {
            var leads = await _context.Customers
                .Include(c => c.CustomerContacts)
                .Where(c => c.Status == CustomerStatus.Lead || c.Status == CustomerStatus.Prospect)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return View(leads);
        }

        // GET: MarketingAutomation/LeadDetails/5
        public async Task<IActionResult> LeadDetails(Guid id)
        {
            var customer = await _context.Customers
                .Include(c => c.CustomerContacts)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }

        // POST: MarketingAutomation/QualifyLead
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QualifyLead(Guid customerId, CustomerStatus newStatus)
        {
            var customer = await _context.Customers.FindAsync(customerId);
            if (customer == null)
            {
                return NotFound();
            }

            customer.Status = newStatus;
            customer.ModifiedAt = DateTime.UtcNow;
            customer.ModifiedBy = GetCurrentUserId();

            await _context.SaveChangesAsync();

            var statusMessage = newStatus == CustomerStatus.Prospect ? "qualified as prospect" : "converted to customer";
            TempData["SuccessMessage"] = $"Lead {statusMessage} successfully!";
            return RedirectToAction(nameof(LeadDetails), new { id = customerId });
        }

        #endregion

        #region 4. Marketing Analytics

        // GET: MarketingAutomation/MarketingAnalytics
        public async Task<IActionResult> MarketingAnalytics()
        {
            var analytics = new MarketingAnalyticsViewModel
            {
                TotalCampaigns = await _context.Campaigns.CountAsync(),
                ActiveCampaigns = await _context.Campaigns.CountAsync(c => c.Status == CampaignStatus.Active),
                CompletedCampaigns = await _context.Campaigns.CountAsync(c => c.Status == CampaignStatus.Completed),
                TotalEmailCampaigns = await _context.EmailCampaigns.CountAsync(),
                TotalLeads = await _context.Customers.CountAsync(c => c.Status == CustomerStatus.Lead || c.Status == CustomerStatus.Prospect)
            };

            // Campaign performance by type
            var campaignPerformance = await _context.Campaigns
                .GroupBy(c => c.CampaignType)
                .Select(g => new CampaignPerformanceStat
                {
                    CampaignType = g.Key,
                    CampaignCount = g.Count(),
                    TotalBudget = g.Sum(c => c.BudgetAmount),
                    ActiveCampaigns = g.Count(c => c.Status == CampaignStatus.Active)
                })
                .ToListAsync();

            analytics.CampaignPerformance = campaignPerformance;

            // Email campaign performance
            var emailPerformance = await _context.EmailCampaigns
                .Where(ec => ec.Status == EmailCampaignStatus.Sent)
                .GroupBy(ec => ec.Campaign.CampaignType)
                .Select(g => new EmailPerformanceStat
                {
                    CampaignType = g.Key,
                    SentCount = g.Sum(ec => ec.TotalRecipients),
                    DeliveredCount = g.Sum(ec => ec.DeliveredCount),
                    OpenedCount = g.Sum(ec => ec.OpenedCount),
                    OpenRate = (double)g.Sum(ec => ec.OpenedCount) / g.Sum(ec => ec.DeliveredCount) * 100
                })
                .ToListAsync();

            analytics.EmailPerformance = emailPerformance;

            return View(analytics);
        }

        // GET: MarketingAutomation/CampaignROI
        //public async Task<IActionResult> CampaignROI()
        //{
        //    var roiData = await _context.Campaigns
        //        .Where(c => c.Status == CampaignStatus.Completed && c.EndDate.HasValue)
        //        .Select(c => new CampaignROI
        //        {
        //            CampaignName = c.CampaignName,
        //            CampaignType = c.CampaignType,
        //            Budget = c.BudgetAmount,
        //            Duration = (c.EndDate.Value - c.StartDate).Days,
        //            LeadsGenerated = _context.Customers.Count(cust =>
        //                cust.Source == c.CampaignName &&
        //                cust.CreatedAt >= c.StartDate &&
        //                cust.CreatedAt <= c.EndDate),
        //            EstimatedRevenue = _context.Opportunities
        //                .Where(o => o.Customer.Source == c.CampaignName && o.SalesStage == SalesStage.ClosedWon)
        //                .Sum(o => o.ActualValue ?? o.EstimatedValue)
        //        })
        //        .Where(c => c.LeadsGenerated > 0)
        //        .OrderByDescending(c => c.ROI)
        //        .ToListAsync();

        //    return View(roiData);
        //}

        #endregion

        #region Helper Methods

        private async Task PopulateCampaignViewData()
        {
            ViewBag.CampaignTypes = new SelectList(Enum.GetValues(typeof(CampaignType)).Cast<CampaignType>());

            ViewBag.Employees = new SelectList(
                await _context.Employees
                    .Where(e => e.Status == EmployeeStatus.Active)
                    .Select(e => new { e.Id, Display = $"{e.FullName} - {e.EmployeeNumber}" })
                    .ToListAsync(),
                "Id", "Display");
        }

        private async Task PopulateEmailCampaignViewData(Guid? campaignId = null)
        {
            ViewBag.Campaigns = new SelectList(
                await _context.Campaigns
                    .Where(c => c.Status == CampaignStatus.Active || c.Status == CampaignStatus.Planning)
                    .Select(c => new { c.Id, Display = $"{c.CampaignName} - {c.CampaignType}" })
                    .ToListAsync(),
                "Id", "Display", campaignId);

            ViewBag.Templates = new SelectList(
                await _context.EmailTemplates
                    .Where(et => et.IsActive)
                    .Select(et => new { et.Id, Display = $"{et.TemplateName} - {et.Category}" })
                    .ToListAsync(),
                "Id", "Display");

            ViewBag.TargetSegments = new List<SelectListItem>
            {
                new SelectListItem { Value = "AllActive", Text = "All Active Customers" },
                new SelectListItem { Value = "LeadsOnly", Text = "Leads Only" },
                new SelectListItem { Value = "ProspectsOnly", Text = "Prospects Only" },
                new SelectListItem { Value = "PremiumTier", Text = "Premium Tier Customers" },
                new SelectListItem { Value = "EnterpriseTier", Text = "Enterprise Tier Customers" }
            };
        }

        private async Task AddEmailRecipients(Guid emailCampaignId, string targetSegment)
        {
            IQueryable<CustomerContact> contactsQuery = _context.CustomerContacts
                .Include(cc => cc.Customer)
                .Where(cc => cc.MarketingCommunicationsOptIn && cc.Customer.DeletedAt == null);

            // Apply segment filters
            switch (targetSegment)
            {
                case "LeadsOnly":
                    contactsQuery = contactsQuery.Where(cc => cc.Customer.Status == CustomerStatus.Lead);
                    break;
                case "ProspectsOnly":
                    contactsQuery = contactsQuery.Where(cc => cc.Customer.Status == CustomerStatus.Prospect);
                    break;
                case "PremiumTier":
                    contactsQuery = contactsQuery.Where(cc => cc.Customer.CustomerTier == CustomerTier.Premium);
                    break;
                case "EnterpriseTier":
                    contactsQuery = contactsQuery.Where(cc => cc.Customer.CustomerTier == CustomerTier.Enterprise);
                    break;
                case "AllActive":
                default:
                    contactsQuery = contactsQuery.Where(cc => cc.Customer.Status == CustomerStatus.Active);
                    break;
            }

            var contacts = await contactsQuery.ToListAsync();

            foreach (var contact in contacts)
            {
                var recipient = new EmailRecipient
                {
                    Id = Guid.NewGuid(),
                    EmailCampaignId = emailCampaignId,
                    CustomerContactId = contact.Id,
                    EmailAddress = contact.Email
                };

                _context.Add(recipient);
            }
        }


        // For models that use Guid for audit fields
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

            return userId; // This returns string, not object
        }


        #endregion
    }

    #region View Models

    public class CampaignViewModel
    {
        [Required]
        [Display(Name = "Campaign Name")]
        public string CampaignName { get; set; }

        [Required]
        [Display(Name = "Campaign Type")]
        public CampaignType CampaignType { get; set; }

        [Required]
        [Display(Name = "Start Date")]
        public DateTime StartDate { get; set; } = DateTime.Today;

        [Display(Name = "End Date")]
        public DateTime? EndDate { get; set; } = DateTime.Today.AddDays(30);

        [Required]
        [Display(Name = "Budget Amount")]
        [Range(0, double.MaxValue)]
        public decimal BudgetAmount { get; set; }

        [Required]
        [Display(Name = "Target Audience")]
        public string TargetAudience { get; set; }

        [Required]
        [Display(Name = "Campaign Goal")]
        public string CampaignGoal { get; set; }

        [Display(Name = "Assigned To")]
        public Guid? AssignedTo { get; set; }
    }

    public class EmailCampaignViewModel
    {
        [Required]
        [Display(Name = "Campaign")]
        public Guid CampaignId { get; set; }

        [Display(Name = "Email Template")]
        public Guid? TemplateId { get; set; }

        [Required]
        [Display(Name = "Email Subject")]
        public string EmailSubject { get; set; }

        [Required]
        [Display(Name = "Sender Name")]
        public string SenderName { get; set; }

        [Required]
        [EmailAddress]
        [Display(Name = "Sender Email")]
        public string SenderEmail { get; set; }

        [Display(Name = "Scheduled Time")]
        public DateTime? ScheduledTime { get; set; } = DateTime.Today.AddHours(10);

        [Required]
        [Display(Name = "Target Segment")]
        public string TargetSegment { get; set; } = "AllActive";
    }

    public class MarketingAnalyticsViewModel
    {
        public int TotalCampaigns { get; set; }
        public int ActiveCampaigns { get; set; }
        public int CompletedCampaigns { get; set; }
        public int TotalEmailCampaigns { get; set; }
        public int TotalLeads { get; set; }
        public List<CampaignPerformanceStat> CampaignPerformance { get; set; } = new();
        public List<EmailPerformanceStat> EmailPerformance { get; set; } = new();
    }

    public class CampaignPerformanceStat
    {
        public CampaignType CampaignType { get; set; }
        public int CampaignCount { get; set; }
        public decimal TotalBudget { get; set; }
        public int ActiveCampaigns { get; set; }
    }

    public class EmailPerformanceStat
    {
        public CampaignType CampaignType { get; set; }
        public int SentCount { get; set; }
        public int DeliveredCount { get; set; }
        public int OpenedCount { get; set; }
        public double OpenRate { get; set; }
    }

    public class CampaignROI
    {
        public string CampaignName { get; set; }
        public CampaignType CampaignType { get; set; }
        public decimal Budget { get; set; }
        public int Duration { get; set; }
        public int LeadsGenerated { get; set; }
        public decimal EstimatedRevenue { get; set; }
        public decimal CostPerLead => LeadsGenerated > 0 ? Budget / LeadsGenerated : 0;
        public decimal ROI => Budget > 0 ? (EstimatedRevenue - Budget) / Budget * 100 : 0;
    }

    #endregion
}
