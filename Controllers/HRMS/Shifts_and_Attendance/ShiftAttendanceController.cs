using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.HRMS;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Sybil_MargretERP.Controllers.HRMS.Shift_and_Attendance
{
    public class ShiftAttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ShiftAttendanceController> _logger;

        public ShiftAttendanceController(ApplicationDbContext context, ILogger<ShiftAttendanceController> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region 1. Attendance Exception Management

        // GET: ShiftAttendance/AttendanceExceptions
        public async Task<IActionResult> AttendanceExceptions()
        {
            var exceptions = await _context.ApprovalInstances
                .Include(ai => ai.Approver)
                .Include(ai => ai.ApprovalLevel)
                .Include(ai => ai.Workflow)
                .Where(ai => ai.EntityType == "AttendanceException" && ai.status == Status.Pending)
                .OrderByDescending(ai => ai.CreatedAt)
                .ToListAsync();

            return View(exceptions);
        }

        // GET: ShiftAttendance/CreateAttendanceException
        public async Task<IActionResult> CreateAttendanceException()
        {
            await PopulateAttendanceExceptionViewData();
            return View();
        }

        // POST: ShiftAttendance/CreateAttendanceException
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAttendanceException(AttendanceExceptionViewModel model)
        {
            if (ModelState.IsValid)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Create approval instance for attendance exception
                    var approvalInstance = new ApprovalInstance
                    {
                        Id = Guid.NewGuid(),
                        EmployeeId = model.EmployeeId,
                        WorkflowId = model.WorkflowId,
                        ApprovalLevelId = await GetFirstApprovalLevelId(model.WorkflowId),
                        EntityType = "AttendanceException",
                        EntityId = Guid.NewGuid(), // This would be the actual attendance record ID in a real system
                        status = Status.Pending,
                        CreatedBy = GetCurrentUserId(),
                        ModifiedBy = GetCurrentUserId()
                    };

                    _context.Add(approvalInstance);

                    // Create automated reminder for escalation
                    var reminder = new AutomatedReminder
                    {
                        Id = Guid.NewGuid(),
                        TemplateId = await GetReminderTemplateId("AttendanceException"),
                        TargetEntityId = approvalInstance.Id,
                        TargetEntityType = "ApprovalInstance",
                        ScheduledAt = DateTime.UtcNow.AddHours(24), // Escalate after 24 hours
                        Status = "Scheduled",
                        Payload = JsonSerializer.Serialize(new
                        {
                            model.ExceptionType,
                            model.ExceptionDate,
                            model.Reason,
                            model.RequiredAction
                        }),
                        CreatedBy = GetCurrentUserId()
                    };

                    _context.Add(reminder);

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["SuccessMessage"] = "Attendance exception submitted for approval!";
                    return RedirectToAction(nameof(AttendanceExceptionDetails), new { id = approvalInstance.Id });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error creating attendance exception");
                    ModelState.AddModelError("", "Error creating attendance exception. Please try again.");
                }
            }

            await PopulateAttendanceExceptionViewData();
            return View(model);
        }

        // GET: ShiftAttendance/AttendanceExceptionDetails/5
        public async Task<IActionResult> AttendanceExceptionDetails(Guid id)
        {
            var approvalInstance = await _context.ApprovalInstances
                .Include(ai => ai.Approver)
                .Include(ai => ai.ApprovalLevel)
                .Include(ai => ai.Workflow)
                .Include(ai => ai.AutomatedReminders)
                .FirstOrDefaultAsync(ai => ai.Id == id);

            if (approvalInstance == null)
            {
                return NotFound();
            }

            return View(approvalInstance);
        }

        #endregion

        #region 2. Shift and Roster Management - Enhanced Methods

        // GET: ShiftAttendance/EmployeeShifts
        public async Task<IActionResult> EmployeeShifts()
        {
            var employees = await _context.Employees
                .Include(e => e.CurrentDepartment)
                .Include(e => e.CurrentDesignation)
                .Where(e => e.Status == EmployeeStatus.Active)
                .OrderBy(e => e.CurrentDepartment.Name)
                .ThenBy(e => e.LastName)
                .ToListAsync();

            return View(employees);
        }

        // GET: ShiftAttendance/ShiftCalendar
        public async Task<IActionResult> ShiftCalendar()
        {
            var shiftData = new ShiftCalendarViewModel
            {
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(30),
                Departments = await _context.Departments.ToListAsync(),
                Locations = await _context.Locations.ToListAsync()
            };

            return View(shiftData);
        }

        // POST: ShiftAttendance/GenerateShiftReport
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateShiftReport(ShiftReportRequest request)
        {
            try
            {
                var reportData = await GenerateShiftReportData(request);

                if (request.ExportFormat == "JSON")
                {
                    var jsonData = JsonSerializer.Serialize(reportData, new JsonSerializerOptions { WriteIndented = true });
                    var fileName = $"shift-report-{request.StartDate:yyyyMMdd}-{request.EndDate:yyyyMMdd}.json";
                    return File(System.Text.Encoding.UTF8.GetBytes(jsonData), "application/json", fileName);
                }
                else if (request.ExportFormat == "CSV")
                {
                    var csvData = ConvertShiftReportToCsv(reportData);
                    var fileName = $"shift-report-{request.StartDate:yyyyMMdd}-{request.EndDate:yyyyMMdd}.csv";
                    return File(System.Text.Encoding.UTF8.GetBytes(csvData), "text/csv", fileName);
                }
                else // PDF
                {
                    // PDF generation would be implemented here
                    TempData["ErrorMessage"] = "PDF export not yet implemented.";
                    return RedirectToAction(nameof(EmployeeShifts));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating shift report");
                TempData["ErrorMessage"] = "Error generating shift report. Please try again.";
                return RedirectToAction(nameof(EmployeeShifts));
            }
        }

        // GET: ShiftAttendance/EmployeeSchedule/{id}
        public async Task<IActionResult> EmployeeSchedule(Guid id)
        {
            var employee = await _context.Employees
                .Include(e => e.CurrentDepartment)
                .Include(e => e.CurrentDesignation)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
            {
                return NotFound();
            }

            // In a real application, you would fetch actual shift data
            var scheduleData = new EmployeeScheduleViewModel
            {
                Employee = employee,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(30)
            };

            return View(scheduleData);
        }

        // GET: ShiftAttendance/GetCalendarData
        [HttpGet]
        public async Task<IActionResult> GetCalendarData(DateTime startDate, DateTime endDate, Guid? departmentId, Guid? locationId)
        {
            try
            {
                // In a real application, this would fetch actual calendar data
                var calendarData = new
                {
                    Employees = await GetEmployeesForCalendar(departmentId, locationId),
                    Shifts = await GetShiftsForPeriod(startDate, endDate, departmentId, locationId),
                    Statistics = await GetCalendarStatistics(startDate, endDate)
                };

                return Ok(calendarData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching calendar data");
                return StatusCode(500, new { error = "Error loading calendar data" });
            }
        }

        private async Task<List<Employee>> GetEmployeesForCalendar(Guid? departmentId, Guid? locationId)
        {
            var query = _context.Employees
                .Include(e => e.CurrentDepartment)
                .Include(e => e.CurrentDesignation)
                .Where(e => e.Status == EmployeeStatus.Active);

            if (departmentId.HasValue)
            {
                query = query.Where(e => e.CurrentDepartmentId == departmentId);
            }

            // Location filtering would be implemented based on your location relationships
            return await query.OrderBy(e => e.FirstName).ThenBy(e => e.LastName).ToListAsync();
        }

        private async Task<object> GetShiftsForPeriod(DateTime startDate, DateTime endDate, Guid? departmentId, Guid? locationId)
        {
            // This is a placeholder - in real application, you would have shift tables
            return new { Message = "Shift data would be loaded from database" };
        }

        private async Task<object> GetCalendarStatistics(DateTime startDate, DateTime endDate)
        {
            return new
            {
                TotalScheduled = await _context.Employees.CountAsync(e => e.Status == EmployeeStatus.Active),
                ActiveEmployees = await _context.Employees.CountAsync(e => e.Status == EmployeeStatus.Active),
                ShiftExceptions = await _context.ApprovalInstances
                    .CountAsync(ai => ai.EntityType == "AttendanceException" &&
                                     ai.CreatedAt >= startDate &&
                                     ai.CreatedAt <= endDate),
                OvertimeHours = 12.5m // This would be calculated from actual data
            };
        }

        #endregion

        #region 3. Attendance Approval Workflow

        // GET: ShiftAttendance/AttendanceApprovals
        public async Task<IActionResult> AttendanceApprovals()
        {
            var currentUserId = GetCurrentUserId();

            var attendanceApprovals = await _context.ApprovalInstances
                .Include(ai => ai.Approver)
                .Include(ai => ai.ApprovalLevel)
                .Include(ai => ai.Workflow)
                .Where(ai => ai.ApproverId == currentUserId &&
                             ai.status == Status.Pending &&
                             ai.EntityType == "AttendanceException")
                .OrderBy(ai => ai.CreatedAt)
                .ToListAsync();

            return View(attendanceApprovals);
        }

        // POST: ShiftAttendance/ApproveAttendanceException
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveAttendanceException(Guid approvalInstanceId, string comments)
        {
            var approvalInstance = await _context.ApprovalInstances
                .Include(ai => ai.Workflow)
                .FirstOrDefaultAsync(ai => ai.Id == approvalInstanceId);

            if (approvalInstance == null)
            {
                return NotFound();
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                approvalInstance.status = Status.Approved;
                approvalInstance.DecisionDate = DateTime.UtcNow;
                approvalInstance.Comments = comments;
                approvalInstance.ModifiedBy = GetCurrentUserId();
                approvalInstance.ModifiedAt = DateTime.UtcNow;

                // Cancel any pending reminders for this approval
                var reminders = await _context.AutomatedReminders
                    .Where(ar => ar.TargetEntityId == approvalInstanceId && ar.Status == "Scheduled")
                    .ToListAsync();

                foreach (var reminder in reminders)
                {
                    reminder.Status = "Cancelled";
                    reminder.ModifiedBy = GetCurrentUserId();
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Attendance exception approved successfully!";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error approving attendance exception");
                TempData["ErrorMessage"] = "Error approving attendance exception. Please try again.";
            }

            return RedirectToAction(nameof(AttendanceApprovals));
        }

        #endregion

        #region 4. Analytics and Reporting

        // GET: ShiftAttendance/Analytics
        public async Task<IActionResult> Analytics()
        {
            var analytics = new AttendanceAnalyticsViewModel
            {
                TotalEmployees = await _context.Employees.CountAsync(e => e.Status == EmployeeStatus.Active),
                PendingExceptions = await _context.ApprovalInstances
                    .CountAsync(ai => ai.EntityType == "AttendanceException" && ai.status == Status.Pending),
                ApprovedExceptions = await _context.ApprovalInstances
                    .CountAsync(ai => ai.EntityType == "AttendanceException" && ai.status == Status.Approved),
                RejectedExceptions = await _context.ApprovalInstances
                    .CountAsync(ai => ai.EntityType == "AttendanceException" && ai.status == Status.Rejected)
            };

            // Department-wise exception statistics
            var departmentStats = await _context.ApprovalInstances
                .Include(ai => ai.Approver)
                    .ThenInclude(e => e.CurrentDepartment)
                .Where(ai => ai.EntityType == "AttendanceException" && ai.CreatedAt >= DateTime.UtcNow.AddMonths(-1))
                .GroupBy(ai => ai.Approver.CurrentDepartment.Name)
                .Select(g => new DepartmentExceptionStat
                {
                    DepartmentName = g.Key,
                    ExceptionCount = g.Count(),
                    ApprovalRate = g.Count(ai => ai.status == Status.Approved) / (double)g.Count()
                })
                .ToListAsync();

            analytics.DepartmentStats = departmentStats;

            return View(analytics);
        }

        // GET: ShiftAttendance/ExceptionTrends
        public async Task<IActionResult> ExceptionTrends()
        {
            var trends = await _context.ApprovalInstances
                .Where(ai => ai.EntityType == "AttendanceException" && ai.CreatedAt >= DateTime.UtcNow.AddMonths(-6))
                .GroupBy(ai => new { Year = ai.CreatedAt.Year, Month = ai.CreatedAt.Month })
                .Select(g => new ExceptionTrend
                {
                    Period = $"{g.Key.Year}-{g.Key.Month:D2}",
                    TotalExceptions = g.Count(),
                    ApprovedExceptions = g.Count(ai => ai.status == Status.Approved),
                    PendingExceptions = g.Count(ai => ai.status == Status.Pending)
                })
                .OrderBy(t => t.Period)
                .ToListAsync();

            return View(trends);
        }

        #endregion

        #region 5. Reminder and Escalation Management

        // GET: ShiftAttendance/PendingReminders
        public async Task<IActionResult> PendingReminders()
        {
            var reminders = await _context.AutomatedReminders
                .Include(ar => ar.Template)
                .Include(ar => ar.DeliveryLogs)
                .Where(ar => ar.TargetEntityType == "ApprovalInstance" && ar.Status == "Scheduled")
                .OrderBy(ar => ar.ScheduledAt)
                .ToListAsync();

            return View(reminders);
        }

        // GET: ShiftAttendance/ReminderLogs
        public async Task<IActionResult> ReminderLogs()
        {
            var logs = await _context.NotificationDeliveryLogs
                .Include(ndl => ndl.Reminder)
                    .ThenInclude(ar => ar.Template)
                .Where(ndl => ndl.Reminder.TargetEntityType == "ApprovalInstance")
                .OrderByDescending(ndl => ndl.SentAt)
                .Take(100)
                .ToListAsync();

            return View(logs);
        }

        #endregion

        #region Helper Methods

        private async Task PopulateAttendanceExceptionViewData()
        {
            ViewBag.Employees = new SelectList(
                await _context.Employees
                    .Where(e => e.Status == EmployeeStatus.Active)
                    .Select(e => new { e.Id, Display = $"{e.FullName} - {e.EmployeeNumber}" })
                    .ToListAsync(),
                "Id", "Display");

            ViewBag.Workflows = new SelectList(
                await _context.ApprovalWorkflows
                    .Where(aw => aw.Name.Contains("Attendance") && aw.IsActive)
                    .ToListAsync(),
                "Id", "Name");
        }

        private async Task<Guid> GetFirstApprovalLevelId(Guid workflowId)
        {
            var firstLevel = await _context.ApprovalLevels
                .Where(al => al.WorkflowId == workflowId)
                .OrderBy(al => al.SequenceNumber)
                .FirstOrDefaultAsync();

            return firstLevel?.Id ?? Guid.Empty;
        }

        private async Task<Guid> GetReminderTemplateId(string templateName)
        {
            var template = await _context.ReminderTemplates
                .FirstOrDefaultAsync(rt => rt.Name.Contains(templateName) && rt.IsActive);

            return template?.Id ?? Guid.Empty;
        }

        private async Task<ShiftReportData> GenerateShiftReportData(ShiftReportRequest request)
        {
            var employees = await _context.Employees
                .Include(e => e.CurrentDepartment)
                .Include(e => e.CurrentDesignation)
                .Where(e => e.Status == EmployeeStatus.Active)
                .ToListAsync();

            // Create tasks for each employee's exception count
            var recordTasks = employees.Select(async e =>
            {
                var exceptionCount = await _context.ApprovalInstances
                    .CountAsync(ai => ai.EmployeeId == e.Id &&
                                    ai.EntityType == "AttendanceException" &&
                                    ai.CreatedAt >= request.StartDate &&
                                    ai.CreatedAt <= request.EndDate);

                return new ShiftRecord
                {
                    EmployeeName = e.FullName,
                    EmployeeNumber = e.EmployeeNumber,
                    Department = e.CurrentDepartment?.Name,
                    Designation = e.CurrentDesignation?.Name,
                    ScheduledHours = 160,
                    ActualHours = 160,
                    ExceptionCount = exceptionCount
                };
            });

            // Wait for all tasks to complete
            var records = await Task.WhenAll(recordTasks);

            var report = new ShiftReportData
            {
                Period = $"{request.StartDate:yyyy-MM-dd} to {request.EndDate:yyyy-MM-dd}",
                GeneratedAt = DateTime.UtcNow,
                TotalEmployees = employees.Count,
                Records = records.ToList()
            };

            return report;
        }

        private string ConvertShiftReportToCsv(ShiftReportData reportData)
        {
            var csvLines = new List<string>
    {
        "Shift Attendance Report",
        $"Period: {reportData.Period}",
        $"Generated: {reportData.GeneratedAt:yyyy-MM-dd HH:mm:ss}",
        ""
    };

            csvLines.Add("EmployeeName,EmployeeNumber,Department,Designation,ScheduledHours,ActualHours,ExceptionCount");
            foreach (var record in reportData.Records)
            {
                csvLines.Add($"{record.EmployeeName},{record.EmployeeNumber},{record.Department},{record.Designation},{record.ScheduledHours},{record.ActualHours},{record.ExceptionCount}");
            }

            csvLines.Add("");
            csvLines.Add($"Total Employees,{reportData.TotalEmployees}");
            csvLines.Add($"Total Scheduled Hours,{reportData.Records.Sum(r => r.ScheduledHours)}");
            csvLines.Add($"Total Actual Hours,{reportData.Records.Sum(r => r.ActualHours)}");
            csvLines.Add($"Total Exceptions,{reportData.Records.Sum(r => r.ExceptionCount)}");

            return string.Join(Environment.NewLine, csvLines);
        }

        private Guid GetCurrentUserId()
        {
            return Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());
        }

        #endregion
    }

    #region View Models

    public class AttendanceExceptionViewModel
    {
        [Required]
        [Display(Name = "Employee")]
        public Guid EmployeeId { get; set; }

        [Required]
        [Display(Name = "Exception Type")]
        public string ExceptionType { get; set; }

        [Required]
        [Display(Name = "Exception Date")]
        public DateTime ExceptionDate { get; set; }

        [Required]
        [Display(Name = "Reason")]
        public string Reason { get; set; }

        [Display(Name = "Required Action")]
        public string RequiredAction { get; set; }

        [Display(Name = "Supporting Documents")]
        public IFormFileCollection SupportingDocuments { get; set; }

        [Required]
        [Display(Name = "Approval Workflow")]
        public Guid WorkflowId { get; set; }
    }

    public class ShiftCalendarViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public List<Department> Departments { get; set; } = new();
        public List<Location> Locations { get; set; } = new();
    }

    public class ShiftReportRequest
    {
        [Required]
        [Display(Name = "Start Date")]
        public DateTime StartDate { get; set; } = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);

        [Required]
        [Display(Name = "End Date")]
        public DateTime EndDate { get; set; } = DateTime.Now;

        [Display(Name = "Department")]
        public Guid? DepartmentId { get; set; }

        [Display(Name = "Location")]
        public Guid? LocationId { get; set; }

        [Required]
        [Display(Name = "Export Format")]
        public string ExportFormat { get; set; } = "JSON";
    }

    public class ShiftReportData
    {
        public string Period { get; set; }
        public DateTime GeneratedAt { get; set; }
        public int TotalEmployees { get; set; }
        public List<ShiftRecord> Records { get; set; } = new();
    }

    public class ShiftRecord
    {
        public string EmployeeName { get; set; }
        public string EmployeeNumber { get; set; }
        public string Department { get; set; }
        public string Designation { get; set; }
        public decimal ScheduledHours { get; set; }
        public decimal ActualHours { get; set; }
        public int ExceptionCount { get; set; }
    }

    public class EmployeeScheduleViewModel
    {
        public Employee Employee { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public List<ShiftAssignment> ShiftAssignments { get; set; } = new();
    }

    public class ShiftAssignment
    {
        public DateTime Date { get; set; }
        public string ShiftType { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Status { get; set; }
        public string Notes { get; set; }
    }

    public class AttendanceAnalyticsViewModel
    {
        public int TotalEmployees { get; set; }
        public int PendingExceptions { get; set; }
        public int ApprovedExceptions { get; set; }
        public int RejectedExceptions { get; set; }
        public int TotalExceptions => PendingExceptions + ApprovedExceptions + RejectedExceptions; // Add this property
        public List<DepartmentExceptionStat> DepartmentStats { get; set; } = new();
    }

    public class DepartmentExceptionStat
    {
        public string DepartmentName { get; set; }
        public int ExceptionCount { get; set; }
        public double ApprovalRate { get; set; }
    }

    public class ExceptionTrend
    {
        public string Period { get; set; }
        public int TotalExceptions { get; set; }
        public int ApprovedExceptions { get; set; }
        public int PendingExceptions { get; set; }
    }

    #endregion
}