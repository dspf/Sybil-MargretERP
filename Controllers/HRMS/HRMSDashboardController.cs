using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.HRMS;
using System.Linq;
using System.Threading.Tasks;

namespace Sybil_MargretERP.Controllers.HRMS
{
    public class HRMSDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HRMSDashboardController> _logger;

        public HRMSDashboardController(ApplicationDbContext context, ILogger<HRMSDashboardController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: HRMSDashboard
        public async Task<IActionResult> Index()
        {
            try
            {
                var dashboardData = new HRMSDashboardViewModel
                {
                    // Employee Statistics
                    TotalEmployees = await _context.Employees.CountAsync(e => e.Status == EmployeeStatus.Active),
                    NewEmployeesThisMonth = await _context.Employees
                        .CountAsync(e => e.JoiningDate.Month == DateTime.Now.Month &&
                                       e.JoiningDate.Year == DateTime.Now.Year),
                    EmployeesOnNotice = await _context.Employees.CountAsync(e => e.Status == EmployeeStatus.OnNotice),

                    // Leave Statistics
                    PendingLeaveApprovals = await _context.LeaveApplications
                        .CountAsync(la => la.Status == LeaveStatus.InProgress),
                    OnLeaveToday = await _context.LeaveApplications
                        .CountAsync(la => la.StartDate <= DateTime.Today &&
                                        la.EndDate >= DateTime.Today &&
                                        la.Status == LeaveStatus.Approved),

                    // Expense Statistics
                    PendingExpenseClaims = await _context.ExpenseClaims
                        .CountAsync(ec => ec.Status == ClaimStatus.Submitted),
                    TotalExpenseAmount = await _context.ExpenseClaims
                        .Where(ec => ec.Status == ClaimStatus.Approved &&
                                   ec.CreatedAt.Month == DateTime.Now.Month)
                        .SumAsync(ec => ec.TotalAmount),

                    // Payroll Statistics
                    FinalSettlementsPending = await _context.FnfCalculations
                        .CountAsync(fnf => fnf.Status == "Pending"),
                    ReimbursementsPending = await _context.ExpenseClaims
                        .CountAsync(ec => ec.PaymentMode == "Payroll" &&
                                        ec.Status == ClaimStatus.Approved)
                };

                // Recent Activities
                dashboardData.RecentActivities = await GetRecentActivities();

                // Department-wise Employee Count
                dashboardData.DepartmentStats = await GetDepartmentStatistics();

                // Upcoming Events
                dashboardData.UpcomingEvents = await GetUpcomingEvents();

                return View(dashboardData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading HRMS dashboard data");
                // Return empty dashboard if there's an error
                return View(new HRMSDashboardViewModel());
            }
        }

        // GET: HRMSDashboard/QuickStats (for AJAX updates)
        public async Task<JsonResult> QuickStats()
        {
            var stats = new
            {
                TotalEmployees = await _context.Employees.CountAsync(e => e.Status == EmployeeStatus.Active),
                PendingApprovals = await _context.ApprovalInstances
                    .CountAsync(ai => ai.status == Status.Pending),
                OnLeaveToday = await _context.LeaveApplications
                    .CountAsync(la => la.StartDate <= DateTime.Today &&
                                    la.EndDate >= DateTime.Today &&
                                    la.Status == LeaveStatus.Approved),
                PendingExpenses = await _context.ExpenseClaims
                    .CountAsync(ec => ec.Status == ClaimStatus.Submitted)
            };

            return Json(stats);
        }

        // GET: HRMSDashboard/EmployeeChart
        public async Task<JsonResult> EmployeeChart()
        {
            var departmentStats = await _context.Employees
                .Include(e => e.CurrentDepartment)
                .Where(e => e.Status == EmployeeStatus.Active && e.CurrentDepartment != null)
                .GroupBy(e => e.CurrentDepartment.Name)
                .Select(g => new
                {
                    Department = g.Key,
                    Count = g.Count()
                })
                .ToListAsync();

            return Json(departmentStats);
        }

        private async Task<List<RecentActivity>> GetRecentActivities()
        {
            var activities = new List<RecentActivity>();

            // Recent employee additions
            var newEmployees = await _context.Employees
                .Where(e => e.CreatedAt >= DateTime.Now.AddDays(-7))
                .OrderByDescending(e => e.CreatedAt)
                .Take(5)
                .Select(e => new RecentActivity
                {
                    Type = "New Employee",
                    Description = $"{e.FullName} joined",
                    Timestamp = e.CreatedAt,
                    Icon = "fas fa-user-plus",
                    Color = "success"
                })
                .ToListAsync();

            activities.AddRange(newEmployees);

            // Recent leave applications
            var recentLeaves = await _context.LeaveApplications
                .Include(la => la.Employee)
                .Where(la => la.CreatedAt >= DateTime.Now.AddDays(-3))
                .OrderByDescending(la => la.CreatedAt)
                .Take(5)
                .Select(la => new RecentActivity
                {
                    Type = "Leave Application",
                    Description = $"{la.Employee.FullName} applied for leave",
                    Timestamp = la.CreatedAt,
                    Icon = "fas fa-calendar-alt",
                    Color = "info"
                })
                .ToListAsync();

            activities.AddRange(recentLeaves);

            // Recent expense claims
            var recentExpenses = await _context.ExpenseClaims
                .Include(ec => ec.Employee)
                .Where(ec => ec.CreatedAt >= DateTime.Now.AddDays(-3))
                .OrderByDescending(ec => ec.CreatedAt)
                .Take(5)
                .Select(ec => new RecentActivity
                {
                    Type = "Expense Claim",
                    Description = $"{ec.Employee.FullName} submitted expense claim",
                    Timestamp = ec.CreatedAt,
                    Icon = "fas fa-receipt",
                    Color = "warning"
                })
                .ToListAsync();

            activities.AddRange(recentExpenses);

            return activities.OrderByDescending(a => a.Timestamp).Take(10).ToList();
        }

        private async Task<List<DepartmentStat>> GetDepartmentStatistics()
        {
            return await _context.Employees
                .Include(e => e.CurrentDepartment)
                .Where(e => e.Status == EmployeeStatus.Active && e.CurrentDepartment != null)
                .GroupBy(e => new { e.CurrentDepartment.Id, e.CurrentDepartment.Name })
                .Select(g => new DepartmentStat
                {
                    DepartmentName = g.Key.Name,
                    EmployeeCount = g.Count(),
                    DepartmentId = g.Key.Id
                })
                .OrderByDescending(d => d.EmployeeCount)
                .ToListAsync();
        }

        private async Task<List<UpcomingEvent>> GetUpcomingEvents()
        {
            var events = new List<UpcomingEvent>();

            // Upcoming birthdays (next 30 days)
            var upcomingBirthdays = await _context.Employees
                .Where(e => e.Status == EmployeeStatus.Active &&
                           e.DateOfBirth.Month == DateTime.Now.Month &&
                           e.DateOfBirth.Day >= DateTime.Now.Day &&
                           e.DateOfBirth.Day <= DateTime.Now.AddDays(30).Day)
                .OrderBy(e => e.DateOfBirth.Day)
                .Take(5)
                .Select(e => new UpcomingEvent
                {
                    Title = $"{e.FullName}'s Birthday",
                    Date = new DateTime(DateTime.Now.Year, e.DateOfBirth.Month, e.DateOfBirth.Day),
                    Type = "Birthday",
                    Icon = "fas fa-birthday-cake"
                })
                .ToListAsync();

            events.AddRange(upcomingBirthdays);

            // Work anniversaries (next 30 days)
            var upcomingAnniversaries = await _context.Employees
                .Where(e => e.Status == EmployeeStatus.Active &&
                           e.JoiningDate.Month == DateTime.Now.Month &&
                           e.JoiningDate.Day >= DateTime.Now.Day &&
                           e.JoiningDate.Day <= DateTime.Now.AddDays(30).Day)
                .OrderBy(e => e.JoiningDate.Day)
                .Take(5)
                .Select(e => new UpcomingEvent
                {
                    Title = $"{e.FullName}'s Work Anniversary",
                    Date = new DateTime(DateTime.Now.Year, e.JoiningDate.Month, e.JoiningDate.Day),
                    Type = "Anniversary",
                    Icon = "fas fa-award"
                })
                .ToListAsync();

            events.AddRange(upcomingAnniversaries);

            return events.OrderBy(e => e.Date).Take(8).ToList();
        }
    }

    #region View Models

    public class HRMSDashboardViewModel
    {
        // Employee Statistics
        public int TotalEmployees { get; set; }
        public int NewEmployeesThisMonth { get; set; }
        public int EmployeesOnNotice { get; set; }

        // Leave Statistics
        public int PendingLeaveApprovals { get; set; }
        public int OnLeaveToday { get; set; }

        // Expense Statistics
        public int PendingExpenseClaims { get; set; }
        public decimal TotalExpenseAmount { get; set; }

        // Payroll Statistics
        public int FinalSettlementsPending { get; set; }
        public int ReimbursementsPending { get; set; }

        // Additional Data
        public List<RecentActivity> RecentActivities { get; set; } = new List<RecentActivity>();
        public List<DepartmentStat> DepartmentStats { get; set; } = new List<DepartmentStat>();
        public List<UpcomingEvent> UpcomingEvents { get; set; } = new List<UpcomingEvent>();
    }

    public class RecentActivity
    {
        public string Type { get; set; }
        public string Description { get; set; }
        public DateTime Timestamp { get; set; }
        public string Icon { get; set; }
        public string Color { get; set; }
    }

    public class DepartmentStat
    {
        public string DepartmentName { get; set; }
        public int EmployeeCount { get; set; }
        public Guid DepartmentId { get; set; }
    }

    public class UpcomingEvent
    {
        public string Title { get; set; }
        public DateTime Date { get; set; }
        public string Type { get; set; }
        public string Icon { get; set; }
    }

    #endregion
}
