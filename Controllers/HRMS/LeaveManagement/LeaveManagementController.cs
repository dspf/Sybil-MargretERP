using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.HRMS;
using System.ComponentModel.DataAnnotations;

namespace Sybil_MargretERP.Controllers.HRMS.LeaveManagement
{
    public class LeaveManagementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<LeaveManagementController> _logger;

        public LeaveManagementController(ApplicationDbContext context, ILogger<LeaveManagementController> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region 1. Leave Types and Policies Management

        // GET: LeaveManagement/LeaveTypes
        public async Task<IActionResult> LeaveTypes()
        {
            var leaveTypes = await _context.LeaveTypes
                .Where(lt => lt.IsActive) // Changed from Status to IsActive
                .OrderBy(lt => lt.Name)
                .ToListAsync();

            return View(leaveTypes);
        }

        // GET: LeaveManagement/CreateLeaveType
        public IActionResult CreateLeaveType()
        {
            return View();
        }

        // POST: LeaveManagement/CreateLeaveType
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateLeaveType(LeaveType leaveType)
        {
            if (ModelState.IsValid)
            {
                leaveType.Id = Guid.NewGuid();
                leaveType.IsActive = true; // Changed from Status
                leaveType.CreatedBy = GetCurrentUserId();
                leaveType.ModifiedBy = GetCurrentUserId();

                _context.Add(leaveType);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Leave type created successfully!";
                return RedirectToAction(nameof(LeaveTypes));
            }

            return View(leaveType);
        }

        // GET: LeaveManagement/EditLeaveType/5
        public async Task<IActionResult> EditLeaveType(Guid id)
        {
            var leaveType = await _context.LeaveTypes.FindAsync(id);
            if (leaveType == null)
            {
                return NotFound();
            }

            return View(leaveType);
        }

        // POST: LeaveManagement/EditLeaveType/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditLeaveType(Guid id, LeaveType leaveType)
        {
            if (id != leaveType.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    leaveType.ModifiedBy = GetCurrentUserId();
                    leaveType.ModifiedAt = DateTime.UtcNow;

                    _context.Update(leaveType);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Leave type updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LeaveTypeExists(leaveType.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(LeaveTypes));
            }

            return View(leaveType);
        }

        // GET: LeaveManagement/LeavePolicies
        public async Task<IActionResult> LeavePolicies()
        {
            var leavePolicies = await _context.LeavePolicies
                .Include(lp => lp.LeaveType)
                .Include(lp => lp.Company)
                .Include(lp => lp.Location)
                .Where(lp => lp.IsActive) // Changed from Status
                .OrderBy(lp => lp.Name)
                .ToListAsync();

            return View(leavePolicies);
        }

        // GET: LeaveManagement/CreateLeavePolicy
        public async Task<IActionResult> CreateLeavePolicy()
        {
            await PopulateLeavePolicyViewData();
            return View();
        }

        // POST: LeaveManagement/CreateLeavePolicy
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateLeavePolicy(LeavePolicy leavePolicy)
        {
            if (ModelState.IsValid)
            {
                leavePolicy.Id = Guid.NewGuid();
                leavePolicy.IsActive = true; // Changed from Status
                leavePolicy.CreatedBy = GetCurrentUserId();
                leavePolicy.ModifiedBy = GetCurrentUserId();

                _context.Add(leavePolicy);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Leave policy created successfully!";
                return RedirectToAction(nameof(LeavePolicies));
            }

            await PopulateLeavePolicyViewData();
            return View(leavePolicy);
        }

        #endregion

        #region 2. Leave Allocation and Balance Management

        // GET: LeaveManagement/LeaveAllocations
        public async Task<IActionResult> LeaveAllocations()
        {
            var allocations = await _context.LeaveAllocations
                .Include(la => la.Employee)
                .Include(la => la.LeavePolicy)
                    .ThenInclude(lp => lp.LeaveType)
                .Include(la => la.LeavePolicy)
                    .ThenInclude(lp => lp.Company)
                .OrderByDescending(la => la.AllocationDate)
                .ToListAsync();

            return View(allocations);
        }

        // GET: LeaveManagement/CreateLeaveAllocation
        public async Task<IActionResult> CreateLeaveAllocation()
        {
            await PopulateLeaveAllocationViewData();
            return View();
        }

        // POST: LeaveManagement/CreateLeaveAllocation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateLeaveAllocation(LeaveAllocation allocation)
        {
            if (ModelState.IsValid)
            {
                allocation.Id = Guid.NewGuid();
                allocation.AllocationDate = DateTime.UtcNow;
                allocation.CreatedBy = GetCurrentUserId();
                allocation.ModifiedBy = GetCurrentUserId();

                _context.Add(allocation);

                // Update or create leave balance
                await UpdateLeaveBalance(allocation);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Leave allocation created successfully!";
                return RedirectToAction(nameof(LeaveAllocations));
            }

            await PopulateLeaveAllocationViewData();
            return View(allocation);
        }

        // GET: LeaveManagement/EmployeeBalances/5
        public async Task<IActionResult> EmployeeBalances(Guid employeeId)
        {
            var employee = await _context.Employees
                .Include(e => e.CurrentDepartment)
                .Include(e => e.CurrentDesignation)
                .FirstOrDefaultAsync(e => e.Id == employeeId);

            if (employee == null)
            {
                return NotFound();
            }

            var balances = await _context.LeaveBalances
                .Include(lb => lb.LeaveType)
                .Where(lb => lb.EmployeeId == employeeId)
                .OrderBy(lb => lb.LeaveType.Name)
                .ToListAsync();

            ViewBag.Employee = employee;
            return View(balances);
        }

        // GET: LeaveManagement/AdjustBalance/5
        public async Task<IActionResult> AdjustBalance(Guid id)
        {
            var balance = await _context.LeaveBalances
                .Include(lb => lb.Employee)
                .Include(lb => lb.LeaveType)
                .FirstOrDefaultAsync(lb => lb.Id == id);

            if (balance == null)
            {
                return NotFound();
            }

            ViewBag.Balance = balance;
            return View();
        }

        // POST: LeaveManagement/AdjustBalance
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdjustBalance(Guid balanceId, decimal adjustmentAmount, string adjustmentReason)
        {
            var balance = await _context.LeaveBalances
                .Include(lb => lb.LeaveType)
                .FirstOrDefaultAsync(lb => lb.Id == balanceId);

            if (balance == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                // Create allocation record for the adjustment
                var allocation = new LeaveAllocation
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = balance.EmployeeId,
                    LeavePolicyId = await GetDefaultLeavePolicyId(balance.LeaveTypeId),
                    AllocationType = "Adjustment", // Using string instead of enum
                    DaysAllocated = (int)adjustmentAmount,
                    AllocationDate = DateTime.UtcNow,
                    EffectiveFrom = DateTime.UtcNow,
                    EffectiveTo = DateTime.UtcNow.AddYears(1),
                    Reason = adjustmentReason,
                    CreatedBy = GetCurrentUserId(),
                    ModifiedBy = GetCurrentUserId()
                };

                _context.Add(allocation);

                // Update balance
                balance.OpeningBalance += adjustmentAmount;
                balance.CurrentBalance += adjustmentAmount;
                balance.ModifiedBy = GetCurrentUserId();
                balance.ModifiedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Balance adjusted by {adjustmentAmount} days successfully!";
                return RedirectToAction(nameof(EmployeeBalances), new { employeeId = balance.EmployeeId });
            }

            ViewBag.Balance = balance;
            return View();
        }

        // GET: LeaveManagement/AllocationDetails/5
        public async Task<IActionResult> AllocationDetails(Guid id)
        {
            var allocation = await _context.LeaveAllocations
                .Include(la => la.Employee)
                .Include(la => la.LeavePolicy)
                    .ThenInclude(lp => lp.LeaveType)
                .Include(la => la.LeavePolicy)
                    .ThenInclude(lp => lp.Company)
                .FirstOrDefaultAsync(la => la.Id == id);

            if (allocation == null)
            {
                return NotFound();
            }

            return View(allocation);
        }

        // GET: LeaveManagement/EditAllocation/5
        public async Task<IActionResult> EditAllocation(Guid id)
        {
            var allocation = await _context.LeaveAllocations
                .Include(la => la.Employee)
                .Include(la => la.LeavePolicy)
                .FirstOrDefaultAsync(la => la.Id == id);

            if (allocation == null)
            {
                return NotFound();
            }

            await PopulateLeaveAllocationViewData();
            return View(allocation);
        }

        // POST: LeaveManagement/EditAllocation/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAllocation(Guid id, LeaveAllocation allocation)
        {
            if (id != allocation.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    allocation.ModifiedBy = GetCurrentUserId();
                    allocation.ModifiedAt = DateTime.UtcNow;

                    _context.Update(allocation);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Leave allocation updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LeaveAllocationExists(allocation.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(LeaveAllocations));
            }

            await PopulateLeaveAllocationViewData();
            return View(allocation);
        }

        // GET: LeaveManagement/BalanceHistory/5
        public async Task<IActionResult> BalanceHistory(Guid id)
        {
            var balance = await _context.LeaveBalances
                .Include(lb => lb.Employee)
                .Include(lb => lb.LeaveType)
                .FirstOrDefaultAsync(lb => lb.Id == id);

            if (balance == null)
            {
                return NotFound();
            }

            // Get allocation history for this balance
            var allocations = await _context.LeaveAllocations
                .Include(la => la.LeavePolicy)
                .Where(la => la.EmployeeId == balance.EmployeeId &&
                             la.LeavePolicy.LeaveTypeId == balance.LeaveTypeId)
                .OrderByDescending(la => la.AllocationDate)
                .ToListAsync();

            ViewBag.Balance = balance;
            return View(allocations);
        }

        // AJAX: LeaveManagement/GetBalanceInfo
        // AJAX: LeaveManagement/GetBalanceInfo
        [HttpGet]
        public async Task<JsonResult> GetBalanceInfo(Guid employeeId, Guid policyId)
        {
            try
            {
                var policy = await _context.LeavePolicies
                    .Include(lp => lp.LeaveType)
                    .FirstOrDefaultAsync(lp => lp.Id == policyId);

                if (policy == null)
                {
                    return Json(new { success = false, message = "Policy not found" });
                }

                var balance = await _context.LeaveBalances
                    .FirstOrDefaultAsync(lb => lb.EmployeeId == employeeId &&
                                             lb.LeaveTypeId == policy.LeaveTypeId);

                return Json(new
                {
                    success = true,
                    currentBalance = balance?.CurrentBalance ?? 0,
                    leaveTypeName = policy.LeaveType?.Name
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting balance info for employee {EmployeeId} and policy {PolicyId}", employeeId, policyId);
                return Json(new { success = false, message = "Error retrieving balance information" });
            }
        }
        private bool LeaveAllocationExists(Guid id)
        {
            return _context.LeaveAllocations.Any(la => la.Id == id);
        }

        #endregion

        #region 3. Leave Applications and Approvals

        // GET: LeaveManagement/LeaveApplications
        public async Task<IActionResult> LeaveApplications()
        {
            var applications = await _context.LeaveApplications
                .Include(la => la.Employee)
                .Include(la => la.LeaveType)
                .Include(la => la.ReplacementEmployee)
                .OrderByDescending(la => la.CreatedAt)
                .ToListAsync();

            return View(applications);
        }

        // GET: LeaveManagement/CreateLeaveApplication
        public async Task<IActionResult> CreateLeaveApplication()
        {
            await PopulateLeaveApplicationViewData();
            return View();
        }

        // POST: LeaveManagement/CreateLeaveApplication
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateLeaveApplication(LeaveApplication application)
        {
            if (ModelState.IsValid)
            {
                // Validate leave balance
                var balance = await _context.LeaveBalances
                    .FirstOrDefaultAsync(lb => lb.EmployeeId == application.EmployeeId &&
                                             lb.LeaveTypeId == application.LeaveTypeId);

                if (balance == null || balance.CurrentBalance < application.TotalDays)
                {
                    ModelState.AddModelError("", "Insufficient leave balance for this application.");
                    await PopulateLeaveApplicationViewData();
                    return View(application);
                }

                application.Id = Guid.NewGuid();
                application.ApplicationNumber = await GenerateApplicationNumber();
                application.Status = LeaveStatus.InProgress; // Using string instead of enum
                application.CreatedBy = GetCurrentUserId();
                application.ModifiedBy = GetCurrentUserId();

                // Initialize status history as JSON string
                var statusHistory = new[]
                {
                    new { Status = "Pending", Timestamp = DateTime.UtcNow, ChangedBy = GetCurrentUserId().ToString() }
                };
                application.StatusHistory = System.Text.Json.JsonSerializer.Serialize(statusHistory);

                _context.Add(application);
                await _context.SaveChangesAsync();

                // Start approval workflow
                await StartLeaveApprovalWorkflow(application);

                TempData["SuccessMessage"] = "Leave application submitted successfully!";
                return RedirectToAction(nameof(LeaveApplicationDetails), new { id = application.Id });
            }

            await PopulateLeaveApplicationViewData();
            return View(application);
        }

        // GET: LeaveManagement/LeaveApplicationDetails/5
        public async Task<IActionResult> LeaveApplicationDetails(Guid id)
        {
            var application = await _context.LeaveApplications
                .Include(la => la.Employee)
                .Include(la => la.LeaveType)
                .Include(la => la.ReplacementEmployee)
                .Include(la => la.MedicalCertificate)
                .FirstOrDefaultAsync(la => la.Id == id);

            // Get approval instances separately since there's no direct navigation
            var approvalInstances = await _context.ApprovalInstances
                .Include(ai => ai.Approver)
                .Where(ai => ai.EntityType == "LeaveApplication" && ai.EntityId == id)
                .ToListAsync();

            ViewBag.ApprovalInstances = approvalInstances;

            if (application == null)
            {
                return NotFound();
            }

            return View(application);
        }

        // GET: LeaveManagement/MyLeaveApplications
        public async Task<IActionResult> MyLeaveApplications()
        {
            var currentUserId = GetCurrentUserId();
            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.Id == currentUserId);

            if (employee == null)
            {
                return NotFound();
            }

            var applications = await _context.LeaveApplications
                .Include(la => la.LeaveType)
                .Include(la => la.ReplacementEmployee)
                .Where(la => la.EmployeeId == currentUserId)
                .OrderByDescending(la => la.CreatedAt)
                .ToListAsync();

            ViewBag.Employee = employee;
            return View(applications);
        }

        #endregion

        #region 4. Leave Approval Workflow

        // GET: LeaveManagement/PendingApprovals
        public async Task<IActionResult> PendingApprovals()
        {
            var currentUserId = GetCurrentUserId();

            var pendingApprovals = await _context.ApprovalInstances
                .Include(ai => ai.ApprovalLevel)
                .Include(ai => ai.Approver)
                .Where(ai => ai.ApproverId == currentUserId &&
                             ai.status == Status.Pending && // Using string
                             ai.EntityType == "LeaveApplication")
                .OrderBy(ai => ai.CreatedAt)
                .ToListAsync();

            // Manually load leave applications for each approval instance
            //foreach (var approval in pendingApprovals)
            //{
            //    approval.Id = await _context.LeaveApplications
            //        .Include(la => la.Employee)
            //        .Include(la => la.LeaveType)
            //        .FirstOrDefaultAsync(la => la.Id == approval.EntityId);
            //}

            return View(pendingApprovals);
        }

        // GET: LeaveManagement/ReviewLeaveApproval/5
        public async Task<IActionResult> ReviewLeaveApproval(Guid id)
        {
            var approvalInstance = await _context.ApprovalInstances
                .Include(ai => ai.ApprovalLevel)
                .Include(ai => ai.Approver)
                .FirstOrDefaultAsync(ai => ai.Id == id);

            if (approvalInstance == null)
            {
                return NotFound();
            }

            // Load the associated leave application
            var leaveApplication = await _context.LeaveApplications
                .Include(la => la.Employee)
                .Include(la => la.LeaveType)
                .Include(la => la.ReplacementEmployee)
                .FirstOrDefaultAsync(la => la.Id == approvalInstance.EntityId);

            if (leaveApplication == null)
            {
                return NotFound();
            }

            if (approvalInstance.ApproverId != GetCurrentUserId())
            {
                TempData["ErrorMessage"] = "You are not authorized to review this approval.";
                return RedirectToAction(nameof(PendingApprovals));
            }

            ViewBag.LeaveApplication = leaveApplication;
            return View(approvalInstance);
        }

        // POST: LeaveManagement/ApproveLeave
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveLeave(Guid approvalInstanceId, string comments)
        {
            var approvalInstance = await _context.ApprovalInstances
                .Include(ai => ai.ApprovalLevel)
                .Include(ai => ai.Workflow)
                    .ThenInclude(aw => aw.ApprovalLevels)
                .FirstOrDefaultAsync(ai => ai.Id == approvalInstanceId);

            if (approvalInstance == null)
            {
                return NotFound();
            }

            // Load the leave application
            var leaveApplication = await _context.LeaveApplications
                .FirstOrDefaultAsync(la => la.Id == approvalInstance.EntityId);

            if (leaveApplication == null)
            {
                return NotFound();
            }

            if (approvalInstance.ApproverId != GetCurrentUserId())
            {
                TempData["ErrorMessage"] = "You are not authorized to approve this request.";
                return RedirectToAction(nameof(PendingApprovals));
            }

            approvalInstance.status = Status.Approved; // Using string
            approvalInstance.Comments = comments;
            approvalInstance.DecisionDate = DateTime.UtcNow;
            approvalInstance.ModifiedBy = GetCurrentUserId();
            approvalInstance.ModifiedAt = DateTime.UtcNow;

            // Check if this is the final approval level
            var nextLevel = await _context.ApprovalLevels
                .Where(al => al.WorkflowId == approvalInstance.WorkflowId &&
                 al.SequenceNumber > approvalInstance.ApprovalLevel.SequenceNumber)
                .OrderBy(al => al.SequenceNumber)
                .FirstOrDefaultAsync();

            if (nextLevel == null)
            {
                // Final approval - update leave application status and balance
                leaveApplication.Status = LeaveStatus.Approved; // Using string
                leaveApplication.ModifiedBy = GetCurrentUserId();
                leaveApplication.ModifiedAt = DateTime.UtcNow;

                // Update leave balance
                await UpdateLeaveBalanceOnApproval(leaveApplication);
            }
            else
            {
                // Create next approval instance
                var nextApprovalInstance = new ApprovalInstance
                {
                    Id = Guid.NewGuid(),
                    WorkflowId = approvalInstance.WorkflowId,
                    ApprovalLevelId = nextLevel.Id,
                    EntityType = approvalInstance.EntityType,
                    EntityId = approvalInstance.EntityId,
                    ApproverId = nextLevel.Id, // This would need logic to determine actual approver
                    status = Status.Pending, // Using string
                    CreatedBy = GetCurrentUserId(),
                    ModifiedBy = GetCurrentUserId()
                };
                _context.Add(nextApprovalInstance);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Leave application approved successfully!";
            return RedirectToAction(nameof(PendingApprovals));
        }

        // POST: LeaveManagement/RejectLeave
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectLeave(Guid approvalInstanceId, string comments)
        {
            var approvalInstance = await _context.ApprovalInstances
                .FirstOrDefaultAsync(ai => ai.Id == approvalInstanceId);

            if (approvalInstance == null)
            {
                return NotFound();
            }

            // Load the leave application
            var leaveApplication = await _context.LeaveApplications
                .FirstOrDefaultAsync(la => la.Id == approvalInstance.EntityId);

            if (leaveApplication == null)
            {
                return NotFound();
            }

            if (approvalInstance.ApproverId != GetCurrentUserId())
            {
                TempData["ErrorMessage"] = "You are not authorized to reject this request.";
                return RedirectToAction(nameof(PendingApprovals));
            }

            approvalInstance.status = Status.Rejected; // Using string
            approvalInstance.Comments = comments;
            approvalInstance.DecisionDate = DateTime.UtcNow;
            approvalInstance.ModifiedBy = GetCurrentUserId();
            approvalInstance.ModifiedAt = DateTime.UtcNow;

            // Update leave application status
            leaveApplication.Status = LeaveStatus.Rejected; // Using string
            leaveApplication.ModifiedBy = GetCurrentUserId();
            leaveApplication.ModifiedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Leave application rejected.";
            return RedirectToAction(nameof(PendingApprovals));
        }

        #endregion

        #region 5. Leave Calendar and Planning

        // GET: LeaveManagement/LeaveCalendar
        public async Task<IActionResult> LeaveCalendar()
        {
            var leaveCalendar = await _context.LeaveCalendars
                .Include(lc => lc.Company)
                .Include(lc => lc.Department)
                .Include(lc => lc.Location)
                .FirstOrDefaultAsync(lc => lc.IsActive); // Changed from Status

            if (leaveCalendar == null)
            {
                // Create default calendar if none exists
                leaveCalendar = await CreateDefaultLeaveCalendar();
            }

            // Get upcoming leave applications
            var upcomingLeaves = await _context.LeaveApplications
                .Include(la => la.Employee)
                .Include(la => la.LeaveType)
                .Where(la => la.Status == LeaveStatus.Approved && // Using string
                            la.StartDate >= DateTime.UtcNow.Date &&
                            la.StartDate <= DateTime.UtcNow.AddMonths(3))
                .OrderBy(la => la.StartDate)
                .ToListAsync();

            ViewBag.UpcomingLeaves = upcomingLeaves;
            return View(leaveCalendar);
        }

        // GET: LeaveManagement/TeamLeaveView
        public async Task<IActionResult> TeamLeaveView()
        {
            var currentUserId = GetCurrentUserId();
            var currentEmployee = await _context.Employees.FindAsync(currentUserId);

            if (currentEmployee == null)
            {
                return NotFound();
            }

            // Get team members (employees in same department reporting to current user)
            var teamLeaves = await _context.LeaveApplications
                .Include(la => la.Employee)
                .Include(la => la.LeaveType)
                .Where(la => la.Employee.CurrentDepartmentId == currentEmployee.CurrentDepartmentId &&
                            la.Status == LeaveStatus.Approved && // Using string
                            la.StartDate >= DateTime.UtcNow.Date)
                .OrderBy(la => la.StartDate)
                .ToListAsync();

            ViewBag.CurrentEmployee = currentEmployee;
            return View(teamLeaves);
        }

        #endregion

        #region 6. Holiday Management

        // GET: LeaveManagement/Holidays
        public async Task<IActionResult> Holidays()
        {
            var holidays = await _context.HolidayLists
                .Include(hl => hl.Company)
                .Include(hl => hl.HolidayEntries)
                .Where(hl => hl.IsActive) // Changed from Status
                .OrderBy(hl => hl.Name)
                .ToListAsync();

            return View(holidays);
        }

        // GET: LeaveManagement/CreateHolidayList
        public async Task<IActionResult> CreateHolidayList()
        {
            await PopulateHolidayListViewData();
            return View();
        }

        // POST: LeaveManagement/CreateHolidayList
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateHolidayList(HolidayList holidayList)
        {
            if (ModelState.IsValid)
            {
                holidayList.Id = Guid.NewGuid();
                holidayList.IsActive = true; // Changed from Status
                holidayList.CreatedBy = GetCurrentUserId();
                holidayList.ModifiedBy = GetCurrentUserId();

                _context.Add(holidayList);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Holiday list created successfully!";
                return RedirectToAction(nameof(Holidays));
            }

            await PopulateHolidayListViewData();
            return View(holidayList);
        }

        // GET: LeaveManagement/HolidayEntries/5
        public async Task<IActionResult> HolidayEntries(Guid holidayListId)
        {
            var holidayList = await _context.HolidayLists
                .Include(hl => hl.HolidayEntries)
                .FirstOrDefaultAsync(hl => hl.Id == holidayListId);

            if (holidayList == null)
            {
                return NotFound();
            }

            ViewBag.HolidayList = holidayList;
            return View(holidayList.HolidayEntries?.ToList() ?? new List<HolidayEntry>());
        }

        // GET: LeaveManagement/AddHolidayEntry/5
        public async Task<IActionResult> AddHolidayEntry(Guid holidayListId)
        {
            var holidayList = await _context.HolidayLists.FindAsync(holidayListId);
            if (holidayList == null)
            {
                return NotFound();
            }

            ViewBag.HolidayList = holidayList;
            return View();
        }

        // POST: LeaveManagement/AddHolidayEntry
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddHolidayEntry(HolidayEntry holidayEntry)
        {
            if (ModelState.IsValid)
            {
                holidayEntry.Id = Guid.NewGuid();
                holidayEntry.CreatedBy = GetCurrentUserId();
                holidayEntry.ModifiedBy = GetCurrentUserId();

                _context.Add(holidayEntry);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Holiday entry added successfully!";
                return RedirectToAction(nameof(HolidayEntries), new { holidayListId = holidayEntry.HolidayListId });
            }

            var holidayList = await _context.HolidayLists.FindAsync(holidayEntry.HolidayListId);
            ViewBag.HolidayList = holidayList;
            return View(holidayEntry);
        }

        #endregion

        #region 7. Block Period Management

        // GET: LeaveManagement/BlockPeriods
        public async Task<IActionResult> BlockPeriods()
        {
            var blockPeriods = await _context.BlockPeriods
                .Include(bp => bp.LeaveCalendar)
                .Where(bp => bp.IsActive) // Changed from Status
                .OrderBy(bp => bp.StartDate)
                .ToListAsync();

            return View(blockPeriods);
        }

        // GET: LeaveManagement/CreateBlockPeriod
        public async Task<IActionResult> CreateBlockPeriod()
        {
            await PopulateBlockPeriodViewData();
            return View();
        }

        // POST: LeaveManagement/CreateBlockPeriod
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateBlockPeriod(BlockPeriod blockPeriod)
        {
            if (ModelState.IsValid)
            {
                blockPeriod.Id = Guid.NewGuid();
                blockPeriod.IsActive = true; // Changed from Status
                blockPeriod.CreatedBy = GetCurrentUserId();
                blockPeriod.ModifiedBy = GetCurrentUserId();

                _context.Add(blockPeriod);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Block period created successfully!";
                return RedirectToAction(nameof(BlockPeriods));
            }

            await PopulateBlockPeriodViewData();
            return View(blockPeriod);
        }

        #endregion

        #region 8. Leave Analytics and Reporting

        // GET: LeaveManagement/Analytics
        public async Task<IActionResult> Analytics()
        {
            var analytics = new LeaveAnalyticsViewModel
            {
                TotalApplications = await _context.LeaveApplications.CountAsync(),
                PendingApprovals = await _context.LeaveApplications.CountAsync(la => la.Status == LeaveStatus.InProgress), // Using string
                ApprovedLeaves = await _context.LeaveApplications.CountAsync(la => la.Status == LeaveStatus.Approved), // Using string
                RejectedLeaves = await _context.LeaveApplications.CountAsync(la => la.Status == LeaveStatus.Rejected) // Using string
            };

            // Leave type distribution
            analytics.LeaveTypeDistribution = await _context.LeaveApplications
                .Include(la => la.LeaveType)
                .GroupBy(la => la.LeaveType.Name)
                .Select(g => new LeaveTypeDistribution
                {
                    LeaveType = g.Key,
                    Count = g.Count(),
                    TotalDays = g.Sum(la => la.TotalDays)
                })
                .ToListAsync();

            // Monthly trends
            analytics.MonthlyTrends = await _context.LeaveApplications
                .Where(la => la.CreatedAt >= DateTime.UtcNow.AddMonths(-12))
                .GroupBy(la => new { la.CreatedAt.Year, la.CreatedAt.Month })
                .Select(g => new MonthlyTrend
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Applications = g.Count(),
                    TotalDays = g.Sum(la => la.TotalDays)
                })
                .OrderBy(mt => mt.Year).ThenBy(mt => mt.Month)
                .ToListAsync();

            // Department-wise usage
            analytics.DepartmentUsage = await _context.LeaveApplications
                .Include(la => la.Employee)
                    .ThenInclude(e => e.CurrentDepartment)
                .Where(la => la.Employee.CurrentDepartment != null)
                .GroupBy(la => la.Employee.CurrentDepartment.Name)
                .Select(g => new DepartmentUsage
                {
                    Department = g.Key,
                    Applications = g.Count(),
                    TotalDays = g.Sum(la => la.TotalDays)
                })
                .ToListAsync();

            return View(analytics);
        }

        // GET: LeaveManagement/LeaveReport
        public async Task<IActionResult> LeaveReport()
        {
            var reportData = await _context.LeaveApplications
                .Include(la => la.Employee)
                .Include(la => la.LeaveType)
                .Include(la => la.ReplacementEmployee)
                .Where(la => la.Status == LeaveStatus.Approved) // Using string
                .OrderByDescending(la => la.StartDate)
                .ToListAsync();

            return View(reportData);
        }

        #endregion

        #region Helper Methods

        private bool LeaveTypeExists(Guid id)
        {
            return _context.LeaveTypes.Any(lt => lt.Id == id);
        }

        private async Task<string> GenerateApplicationNumber()
        {
            var lastApplication = await _context.LeaveApplications
                .OrderByDescending(la => la.ApplicationNumber)
                .FirstOrDefaultAsync();

            if (lastApplication == null || string.IsNullOrEmpty(lastApplication.ApplicationNumber))
            {
                return $"LV-{DateTime.Now:yyyyMMdd}-0001";
            }

            var numberPart = lastApplication.ApplicationNumber.Split('-').Last();
            if (int.TryParse(numberPart, out int lastNumber))
            {
                return $"LV-{DateTime.Now:yyyyMMdd}-{(lastNumber + 1).ToString("D4")}";
            }

            return $"LV-{DateTime.Now:yyyyMMddHHmmss}";
        }

        private async Task UpdateLeaveBalance(LeaveAllocation allocation)
        {
            // First get the leave type ID from the policy
            var leaveTypeId = await GetLeaveTypeFromPolicy(allocation.LeavePolicyId);

            // Then query the balance
            var balance = await _context.LeaveBalances
                .FirstOrDefaultAsync(lb => lb.EmployeeId == allocation.EmployeeId &&
                                         lb.LeaveTypeId == leaveTypeId);

            if (balance == null)
            {
                balance = new LeaveBalance
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = allocation.EmployeeId,
                    LeaveTypeId = leaveTypeId,
                    OpeningBalance = allocation.DaysAllocated,
                    Accrued = 0,
                    Consumed = 0,
                    Encashed = 0,
                    Adjusted = 0,
                    CurrentBalance = allocation.DaysAllocated,
                    BalanceAsOf = DateTime.UtcNow,
                    CreatedBy = GetCurrentUserId(),
                    ModifiedBy = GetCurrentUserId()
                };
                _context.Add(balance);
            }
            else
            {
                balance.OpeningBalance += allocation.DaysAllocated;
                balance.CurrentBalance += allocation.DaysAllocated;
                balance.ModifiedBy = GetCurrentUserId();
                balance.ModifiedAt = DateTime.UtcNow;
                _context.Update(balance);
            }
        }

        private async Task UpdateLeaveBalanceOnApproval(LeaveApplication application)
        {
            var balance = await _context.LeaveBalances
                .FirstOrDefaultAsync(lb => lb.EmployeeId == application.EmployeeId &&
                                         lb.LeaveTypeId == application.LeaveTypeId);

            if (balance != null)
            {
                balance.Consumed += application.TotalDays;
                balance.CurrentBalance -= application.TotalDays;
                balance.ModifiedBy = GetCurrentUserId();
                balance.ModifiedAt = DateTime.UtcNow;
                _context.Update(balance);
            }
        }

        private async Task<Guid> GetLeaveTypeFromPolicy(Guid leavePolicyId)
        {
            var policy = await _context.LeavePolicies
                .Include(lp => lp.LeaveType)
                .FirstOrDefaultAsync(lp => lp.Id == leavePolicyId);

            return policy?.LeaveTypeId ?? Guid.Empty;
        }

        private async Task<Guid> GetDefaultLeavePolicyId(Guid leaveTypeId)
        {
            var policy = await _context.LeavePolicies
                .FirstOrDefaultAsync(lp => lp.LeaveTypeId == leaveTypeId && lp.IsDefault);

            return policy?.Id ?? Guid.Empty;
        }

        private async Task StartLeaveApprovalWorkflow(LeaveApplication application)
        {
            var workflow = await _context.ApprovalWorkflows
                .Include(aw => aw.ApprovalLevels)
                .Where(aw => aw.WorkflowType == "LeaveApplication" && aw.IsActive)
                .OrderBy(aw => aw.priority)
                .FirstOrDefaultAsync();

            if (workflow != null)
            {
                var firstLevel = workflow.ApprovalLevels.OrderBy(al => al.SequenceNumber).FirstOrDefault();
                if (firstLevel != null)
                {
                    var approvalInstance = new ApprovalInstance
                    {
                        Id = Guid.NewGuid(),
                        WorkflowId = workflow.Id,
                        ApprovalLevelId = firstLevel.Id,
                        EntityId = application.Id,
                        EntityType = "LeaveApplication",
                        ApproverId = firstLevel.Id, // This would need logic to determine actual approver
                        status = Status.Pending, // Using string
                        CreatedBy = GetCurrentUserId(),
                        ModifiedBy = GetCurrentUserId()
                    };
                    _context.Add(approvalInstance);
                }
            }
        }

        private async Task<LeaveCalendar> CreateDefaultLeaveCalendar()
        {
            var calendar = new LeaveCalendar
            {
                Id = Guid.NewGuid(),
                Name = "Default Leave Calendar",
                CalendarYear = DateTime.UtcNow.Year,
                IsActive = true, // Changed from Status
                CreatedBy = GetCurrentUserId(),
                ModifiedBy = GetCurrentUserId()
            };

            _context.Add(calendar);
            await _context.SaveChangesAsync();

            return calendar;
        }

        private async Task PopulateLeavePolicyViewData()
        {
            ViewBag.LeaveTypes = new SelectList(await _context.LeaveTypes.Where(lt => lt.IsActive).ToListAsync(), "Id", "Name");
            ViewBag.Companies = new SelectList(await _context.Companies.Where(c => c.Status == Status.Active).ToListAsync(), "Id", "LegalName");
            ViewBag.Locations = new SelectList(await _context.Locations.Where(l => l.Status == Status.Active).ToListAsync(), "Id", "Name");
        }

        private async Task PopulateLeaveAllocationViewData()
        {
            ViewBag.Employees = new SelectList(await _context.Employees.Where(e => e.Status == EmployeeStatus.Active).ToListAsync(), "Id", "FullName");
            ViewBag.LeavePolicies = new SelectList(await _context.LeavePolicies.Where(lp => lp.IsActive).ToListAsync(), "Id", "Name");
        }

        private async Task PopulateLeaveApplicationViewData()
        {
            ViewBag.Employees = new SelectList(await _context.Employees.Where(e => e.Status == EmployeeStatus.Active).ToListAsync(), "Id", "FullName");
            ViewBag.LeaveTypes = new SelectList(await _context.LeaveTypes.Where(lt => lt.IsActive).ToListAsync(), "Id", "Name");
            ViewBag.ReplacementEmployees = new SelectList(await _context.Employees.Where(e => e.Status == EmployeeStatus.Active).ToListAsync(), "Id", "FullName");
        }

        private async Task PopulateHolidayListViewData()
        {
            ViewBag.Companies = new SelectList(await _context.Companies.Where(c => c.Status == Status.Active).ToListAsync(), "Id", "LegalName");
        }

        private async Task PopulateBlockPeriodViewData()
        {
            ViewBag.LeaveCalendars = new SelectList(await _context.LeaveCalendars.Where(lc => lc.IsActive).ToListAsync(), "Id", "Name");
        }

        private Guid GetCurrentUserId()
        {
            // Implement your logic to get current user ID
            return Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());
        }

        #endregion
    }

    #region View Models

    public class LeaveAnalyticsViewModel
    {
        public int TotalApplications { get; set; }
        public int PendingApprovals { get; set; }
        public int ApprovedLeaves { get; set; }
        public int RejectedLeaves { get; set; }
        public List<LeaveTypeDistribution> LeaveTypeDistribution { get; set; } = new();
        public List<MonthlyTrend> MonthlyTrends { get; set; } = new();
        public List<DepartmentUsage> DepartmentUsage { get; set; } = new();
    }

    public class LeaveTypeDistribution
    {
        public string LeaveType { get; set; }
        public int Count { get; set; }
        public decimal TotalDays { get; set; }
    }

    public class MonthlyTrend
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int Applications { get; set; }
        public decimal TotalDays { get; set; }
    }

    public class DepartmentUsage
    {
        public string Department { get; set; }
        public int Applications { get; set; }
        public decimal TotalDays { get; set; }
    }

    public class CreateLeaveApplicationRequest
    {
        [Required]
        public Guid EmployeeId { get; set; }

        [Required]
        public Guid LeaveTypeId { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        public bool IsHalfDay { get; set; }
        public string HalfDayType { get; set; }

        [Required]
        [StringLength(500)]
        public string Reason { get; set; }

        public Guid? ReplacementEmployeeId { get; set; }
        public string ContactAddress { get; set; }
        public string ContactNumber { get; set; }
        public IFormFile MedicalCertificate { get; set; }
    }

    #endregion
}