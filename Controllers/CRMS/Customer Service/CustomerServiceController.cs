using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.CRMS.Core_Customer_Models;
using Sybil_MargretERP.Models.CRMS.Customer_Service___Support_Models;
using Sybil_MargretERP.Models.HRMS;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Sybil_MargretERP.Controllers.CRMS.Customer_Service_Management
{
    public class CustomerServiceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CustomerServiceController> _logger;

        public CustomerServiceController(ApplicationDbContext context, ILogger<CustomerServiceController> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region 1. Ticket Management

        // GET: CustomerService/SupportTickets
        public async Task<IActionResult> SupportTickets()
        {
            var tickets = await _context.SupportTickets
                .Include(t => t.Customer)
                .Include(t => t.AssignedToEmployee)
                .Include(t => t.TicketActivities)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return View(tickets);
        }

        // GET: CustomerService/TicketDetails/5
        public async Task<IActionResult> TicketDetails(Guid id)
        {
            var ticket = await _context.SupportTickets
                .Include(t => t.Customer)
                .Include(t => t.AssignedToEmployee)
                .Include(t => t.TicketActivities)
                    .ThenInclude(ta => ta.PerformedByEmployee)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (ticket == null)
            {
                return NotFound();
            }

            return View(ticket);
        }

        // GET: CustomerService/CreateTicket
        public async Task<IActionResult> CreateTicket()
        {
            await PopulateTicketViewData();
            return View();
        }

        // POST: CustomerService/CreateTicket
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTicket(SupportTicketViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var ticket = new SupportTicket
                    {
                        Id = Guid.NewGuid(),
                        TicketNumber = await GenerateTicketNumber(),
                        CustomerId = model.CustomerId,
                        Subject = model.Subject,
                        Description = model.Description,
                        TicketType = model.TicketType,
                        Priority = model.Priority,
                        Status = TicketStatus.New,
                        AssignedTo = model.AssignedTo,
                        FirstResponseDue = CalculateFirstResponseDue(model.Priority),
                        ResolutionDue = CalculateResolutionDue(model.Priority),
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = GetCurrentUserId()
                    };

                    _context.Add(ticket);

                    // Create initial activity
                    var activity = new TicketActivity
                    {
                        Id = Guid.NewGuid(),
                        SupportTicketId = ticket.Id,
                        ActivityType = "Created",
                        Description = "Ticket created",
                        PerformedBy = GetCurrentUserIdGuid(),
                        PerformedAt = DateTime.UtcNow
                    };

                    _context.Add(activity);

                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Support ticket created successfully!";
                    return RedirectToAction(nameof(TicketDetails), new { id = ticket.Id });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating support ticket");
                    ModelState.AddModelError("", "Error creating support ticket. Please try again.");
                }
            }

            await PopulateTicketViewData();
            return View(model);
        }

        // POST: CustomerService/UpdateTicketStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateTicketStatus(Guid ticketId, TicketStatus status, string notes)
        {
            var ticket = await _context.SupportTickets.FindAsync(ticketId);
            if (ticket == null)
            {
                return NotFound();
            }

            var oldStatus = ticket.Status;
            ticket.Status = status;

            if (status == TicketStatus.Resolved)
            {
                ticket.ResolvedAt = DateTime.UtcNow;
            }
            else if (status == TicketStatus.Closed && ticket.ResolvedAt == null)
            {
                ticket.ResolvedAt = DateTime.UtcNow;
            }

            ticket.ModifiedAt = DateTime.UtcNow;
            ticket.ModifiedBy = GetCurrentUserId();

            // Record activity
            var activity = new TicketActivity
            {
                Id = Guid.NewGuid(),
                SupportTicketId = ticketId,
                ActivityType = "StatusChange",
                Description = $"Status changed from {oldStatus} to {status}. {notes}",
                PerformedBy = GetCurrentUserIdGuid(),
                PerformedAt = DateTime.UtcNow
            };

            _context.Add(activity);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Ticket status updated to {status}!";
            return RedirectToAction(nameof(TicketDetails), new { id = ticketId });
        }

        // POST: CustomerService/AddTicketActivity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTicketActivity(Guid ticketId, string activityType, string description)
        {
            var activity = new TicketActivity
            {
                Id = Guid.NewGuid(),
                SupportTicketId = ticketId,
                ActivityType = activityType,
                Description = description,
                PerformedBy = GetCurrentUserIdGuid(), // Use Guid version
                PerformedAt = DateTime.UtcNow
            };

            _context.Add(activity);

            // Update ticket modified timestamp
            var ticket = await _context.SupportTickets.FindAsync(ticketId);
            if (ticket != null)
            {
                ticket.ModifiedAt = DateTime.UtcNow;
                ticket.ModifiedBy = GetCurrentUserId(); // Use string version for audit
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Activity added successfully!";
            return RedirectToAction(nameof(TicketDetails), new { id = ticketId });
        }
        #endregion

        #region 2. SLA Management

        // GET: CustomerService/SLAMetrics
        public async Task<IActionResult> SLAMetrics()
        {
            var metrics = new SLAMetricsViewModel
            {
                TotalTickets = await _context.SupportTickets.CountAsync(),
                OpenTickets = await _context.SupportTickets.CountAsync(t => t.Status == TicketStatus.New || t.Status == TicketStatus.InProgress),
                ResolvedTickets = await _context.SupportTickets.CountAsync(t => t.Status == TicketStatus.Resolved || t.Status == TicketStatus.Closed),
                BreachedTickets = await _context.SupportTickets
                    .CountAsync(t => t.FirstResponseDue.HasValue && t.FirstResponseAt.HasValue &&
                                   t.FirstResponseAt > t.FirstResponseDue)
            };

            // SLA compliance by priority
            var slaByPriority = await _context.SupportTickets
                .Where(t => t.FirstResponseAt.HasValue && t.FirstResponseDue.HasValue)
                .GroupBy(t => t.Priority)
                .Select(g => new SLAByPriority
                {
                    Priority = g.Key,
                    TotalTickets = g.Count(),
                    MetSLA = g.Count(t => t.FirstResponseAt <= t.FirstResponseDue),
                    AverageResponseTime = g.Average(t => (t.FirstResponseAt.Value - t.CreatedAt).TotalHours)
                })
                .ToListAsync();

            metrics.SLAByPriority = slaByPriority;

            return View(metrics);
        }

        // GET: CustomerService/SLABreaches
        public async Task<IActionResult> SLABreaches()
        {
            var breaches = await _context.SupportTickets
                .Include(t => t.Customer)
                .Include(t => t.AssignedToEmployee)
                .Where(t => t.FirstResponseDue.HasValue && t.FirstResponseAt.HasValue &&
                           t.FirstResponseAt > t.FirstResponseDue)
                .OrderByDescending(t => t.FirstResponseDue)
                .ToListAsync();

            return View(breaches);
        }

        #endregion

        #region 3. Knowledge Base Management

        // GET: CustomerService/KnowledgeBase
        public async Task<IActionResult> KnowledgeBase(string searchTerm = null, Guid? categoryId = null)
        {
            var query = _context.KnowledgeBaseArticles
                .Include(a => a.Category)
                .Include(a => a.AuthorEmployee)
                .Where(a => a.Status == ArticleStatus.Published);

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(a => a.Title.Contains(searchTerm) || a.Content.Contains(searchTerm));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(a => a.CategoryId == categoryId);
            }

            var articles = await query
                .OrderByDescending(a => a.ViewCount)
                .ThenByDescending(a => a.PublishedDate)
                .ToListAsync();

            ViewBag.Categories = await _context.KbCategories.ToListAsync();
            ViewBag.SearchTerm = searchTerm;
            ViewBag.CategoryId = categoryId;

            return View(articles);
        }

        // GET: CustomerService/ArticleDetails/5
        public async Task<IActionResult> ArticleDetails(Guid id)
        {
            var article = await _context.KnowledgeBaseArticles
                .Include(a => a.Category)
                .Include(a => a.AuthorEmployee)
                .FirstOrDefaultAsync(a => a.Id == id && a.Status == ArticleStatus.Published);

            if (article == null)
            {
                return NotFound();
            }

            // Increment view count
            article.ViewCount++;
            await _context.SaveChangesAsync();

            return View(article);
        }

        // GET: CustomerService/CreateArticle
        public async Task<IActionResult> CreateArticle()
        {
            var article = new KnowledgeBaseArticle
            {
                AuthorId = GetCurrentUserIdGuid(), // FOREIGN KEY - Guid
                CreatedBy = GetCurrentUserId()     // AUDIT FIELD - string
            };
            await PopulateArticleViewData();
            return View();
        }

        // POST: CustomerService/CreateArticle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateArticle(KnowledgeBaseArticleViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var article = new KnowledgeBaseArticle
                    {
                        Id = Guid.NewGuid(),
                        ArticleNumber = await GenerateArticleNumber(),
                        Title = model.Title,
                        Content = model.Content,
                        CategoryId = model.CategoryId,
                        Status = model.Status,
                        PublishedDate = model.Status == ArticleStatus.Published ? DateTime.UtcNow : (DateTime?)null,
                        AuthorId = Guid.Parse(GetCurrentUserId()), // Convert string to Guid
                        Tags = model.Tags?.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                  .Select(t => t.Trim())
                                  .ToArray() ?? Array.Empty<string>(),
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = GetCurrentUserId() // Keep as string for audit
                    };

                    _context.Add(article);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Knowledge base article created successfully!";
                    return RedirectToAction(nameof(ArticleDetails), new { id = article.Id });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating knowledge base article");
                    ModelState.AddModelError("", "Error creating article. Please try again.");
                }
            }

            await PopulateArticleViewData();
            return View(model);
        }

        #endregion

        #region 4. Customer Satisfaction

        // GET: CustomerService/CustomerSatisfaction
        public async Task<IActionResult> CustomerSatisfaction()
        {
            var satisfactionData = new CustomerSatisfactionViewModel
            {
                TotalTicketsWithRating = await _context.SupportTickets
                    .CountAsync(t => t.SatisfactionRating.HasValue),
                AverageRating = await _context.SupportTickets
                    .Where(t => t.SatisfactionRating.HasValue)
                    .AverageAsync(t => t.SatisfactionRating.Value),
                HighSatisfaction = await _context.SupportTickets
                    .CountAsync(t => t.SatisfactionRating.HasValue && t.SatisfactionRating >= 4),
                LowSatisfaction = await _context.SupportTickets
                    .CountAsync(t => t.SatisfactionRating.HasValue && t.SatisfactionRating <= 2)
            };

            // Satisfaction by ticket type
            var satisfactionByType = await _context.SupportTickets
                .Where(t => t.SatisfactionRating.HasValue)
                .GroupBy(t => t.TicketType)
                .Select(g => new SatisfactionByType
                {
                    TicketType = g.Key,
                    AverageRating = g.Average(t => t.SatisfactionRating.Value),
                    ResponseCount = g.Count()
                })
                .ToListAsync();

            satisfactionData.SatisfactionByType = satisfactionByType;

            return View(satisfactionData);
        }

        // POST: CustomerService/RecordSatisfaction
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordSatisfaction(Guid ticketId, short rating, string feedback)
        {
            var ticket = await _context.SupportTickets.FindAsync(ticketId);
            if (ticket == null)
            {
                return NotFound();
            }

            ticket.SatisfactionRating = rating;
            ticket.ModifiedAt = DateTime.UtcNow;
            ticket.ModifiedBy = GetCurrentUserId();

            // Record feedback as activity
            var activity = new TicketActivity
            {
                Id = Guid.NewGuid(),
                SupportTicketId = ticketId,
                ActivityType = "Feedback",
                Description = $"Customer satisfaction rating: {rating}/5. Feedback: {feedback}",
                PerformedBy = GetCurrentUserIdGuid(),
                PerformedAt = DateTime.UtcNow
            };

            _context.Add(activity);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Satisfaction rating recorded successfully!";
            return RedirectToAction(nameof(TicketDetails), new { id = ticketId });
        }

        #endregion

        #region Helper Methods

        private async Task PopulateTicketViewData()
        {
            ViewBag.Customers = new SelectList(
                await _context.Customers
                    .Where(c => c.DeletedAt == null && c.Status == CustomerStatus.Active)
                    .Select(c => new { c.Id, Display = $"{c.CustomerName} - {c.CustomerNumber}" })
                    .ToListAsync(),
                "Id", "Display");

            ViewBag.TicketTypes = new SelectList(Enum.GetValues(typeof(TicketType)).Cast<TicketType>());
            ViewBag.Priorities = new SelectList(Enum.GetValues(typeof(TPriority)).Cast<TPriority>());

            ViewBag.Employees = new SelectList(
                await _context.Employees
                    .Where(e => e.Status == EmployeeStatus.Active)
                    .Select(e => new { e.Id, Display = $"{e.FullName} - {e.EmployeeNumber}" })
                    .ToListAsync(),
                "Id", "Display");
        }

        private async Task PopulateArticleViewData()
        {
            ViewBag.Categories = new SelectList(
                await _context.KbCategories.ToListAsync(),
                "Id", "Name");

            ViewBag.ArticleStatuses = new SelectList(Enum.GetValues(typeof(ArticleStatus)).Cast<ArticleStatus>());
        }

        private async Task<string> GenerateTicketNumber()
        {
            var lastTicket = await _context.SupportTickets
                .OrderByDescending(t => t.CreatedAt)
                .FirstOrDefaultAsync();

            var lastNumber = lastTicket?.TicketNumber != null
                ? int.Parse(lastTicket.TicketNumber.Replace("TICK", ""))
                : 0;

            return $"TICK{(lastNumber + 1):D6}";
        }

        private async Task<string> GenerateArticleNumber()
        {
            var lastArticle = await _context.KnowledgeBaseArticles
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefaultAsync();

            var lastNumber = lastArticle?.ArticleNumber != null
                ? int.Parse(lastArticle.ArticleNumber.Replace("KB", ""))
                : 0;

            return $"KB{(lastNumber + 1):D6}";
        }

        private DateTime? CalculateFirstResponseDue(TPriority priority)
        {
            return priority switch
            {
                TPriority.Critical => DateTime.UtcNow.AddHours(1),
                TPriority.High => DateTime.UtcNow.AddHours(4),
                TPriority.Medium => DateTime.UtcNow.AddHours(8),
                TPriority.Low => DateTime.UtcNow.AddHours(24),
                _ => DateTime.UtcNow.AddHours(8)
            };
        }

        private DateTime? CalculateResolutionDue(TPriority priority)
        {
            return priority switch
            {
                TPriority.Critical => DateTime.UtcNow.AddDays(1),
                TPriority.High => DateTime.UtcNow.AddDays(3),
                TPriority.Medium => DateTime.UtcNow.AddDays(7),
                TPriority.Low => DateTime.UtcNow.AddDays(14),
                _ => DateTime.UtcNow.AddDays(7)
            };
        }

        // FIXED: Returns string to match model property types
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


        #endregion
    }

    #region View Models

    public class SupportTicketViewModel
    {
        [Required]
        [Display(Name = "Customer")]
        public Guid CustomerId { get; set; }

        [Required]
        [Display(Name = "Subject")]
        public string Subject { get; set; }

        [Required]
        [Display(Name = "Description")]
        public string Description { get; set; }

        [Required]
        [Display(Name = "Ticket Type")]
        public TicketType TicketType { get; set; }

        [Required]
        [Display(Name = "Priority")]
        public TPriority Priority { get; set; }

        [Display(Name = "Assigned To")]
        public Guid? AssignedTo { get; set; }
    }

    public class KnowledgeBaseArticleViewModel
    {
        [Required]
        [Display(Name = "Title")]
        public string Title { get; set; }

        [Required]
        [Display(Name = "Content")]
        public string Content { get; set; }

        [Display(Name = "Category")]
        public Guid? CategoryId { get; set; }

        [Required]
        [Display(Name = "Status")]
        public ArticleStatus Status { get; set; } = ArticleStatus.Draft;

        [Display(Name = "Tags (comma-separated)")]
        public string Tags { get; set; }
    }

    public class SLAMetricsViewModel
    {
        public int TotalTickets { get; set; }
        public int OpenTickets { get; set; }
        public int ResolvedTickets { get; set; }
        public int BreachedTickets { get; set; }
        public double SLAPerformance => TotalTickets > 0 ? (double)(TotalTickets - BreachedTickets) / TotalTickets * 100 : 0;
        public List<SLAByPriority> SLAByPriority { get; set; } = new();
    }

    public class SLAByPriority
    {
        public TPriority Priority { get; set; }
        public int TotalTickets { get; set; }
        public int MetSLA { get; set; }
        public double SLAPerformance => TotalTickets > 0 ? (double)MetSLA / TotalTickets * 100 : 0;
        public double AverageResponseTime { get; set; }
    }

    public class CustomerSatisfactionViewModel
    {
        public int TotalTicketsWithRating { get; set; }
        public double AverageRating { get; set; }
        public int HighSatisfaction { get; set; }
        public int LowSatisfaction { get; set; }
        public double SatisfactionRate => TotalTicketsWithRating > 0 ? (double)HighSatisfaction / TotalTicketsWithRating * 100 : 0;
        public List<SatisfactionByType> SatisfactionByType { get; set; } = new();
    }

    public class SatisfactionByType
    {
        public TicketType TicketType { get; set; }
        public double AverageRating { get; set; }
        public int ResponseCount { get; set; }
    }

    #endregion
}