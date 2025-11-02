using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.HRMS;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Sybil_MargretERP.Controllers.HRMS.ExpenseManagement
{
    public class ExpenseManagementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ExpenseManagementController> _logger;

        public ExpenseManagementController(ApplicationDbContext context, ILogger<ExpenseManagementController> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region 1. Expense Claims Management

        // GET: ExpenseManagement
        public async Task<IActionResult> Index()
        {
            var claims = await _context.ExpenseClaims
                .Include(ec => ec.Employee)
                .Include(ec => ec.Company)
                .Include(ec => ec.ExpenseItems)
                .Where(ec => ec.Status != ClaimStatus.Deleted)
                .OrderByDescending(ec => ec.CreatedAt)
                .ToListAsync();

            return View(claims);
        }

        // GET: ExpenseManagement/Details/5
        public async Task<IActionResult> Details(Guid id)
        {
            var claim = await _context.ExpenseClaims
                .Include(ec => ec.Employee)
                .Include(ec => ec.Company)
                .Include(ec => ec.ExpenseItems)
                    .ThenInclude(ei => ei.ClaimCategory)
                .Include(ec => ec.ExpenseItems)
                    .ThenInclude(ei => ei.TaxCalculations)
                .Include(ec => ec.ExpenseItems)
                    .ThenInclude(ei => ei.Document)
                .Include(ec => ec.ApprovalInstances)
                    .ThenInclude(ai => ai.Approver)
                .FirstOrDefaultAsync(ec => ec.Id == id);

            if (claim == null)
            {
                return NotFound();
            }

            return View(claim);
        }

        // GET: ExpenseManagement/Create
        public async Task<IActionResult> Create()
        {
            await PopulateExpenseClaimViewData();
            return View();
        }

        // POST: ExpenseManagement/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ExpenseClaim claim, List<ExpenseItem> expenseItems)
        {
            if (ModelState.IsValid)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    claim.Id = Guid.NewGuid();
                    claim.ClaimNumber = await GenerateClaimNumber();
                    claim.Status = ClaimStatus.Draft;
                    claim.CreatedBy = GetCurrentUserId();
                    claim.ModifiedBy = GetCurrentUserId();

                    _context.Add(claim);

                    // Add expense items
                    if (expenseItems != null && expenseItems.Any())
                    {
                        foreach (var item in expenseItems)
                        {
                            item.Id = Guid.NewGuid();
                            item.ClaimId = claim.Id;
                            item.CreatedBy = GetCurrentUserId();
                            item.ModifiedBy = GetCurrentUserId();

                            // Calculate VAT if applicable
                            if (item.isVatRateApplied && item.VATRate > 0)
                            {
                                item.VatAmount = item.VatAmount * (item.VATRate / 100);
                            }

                            _context.Add(item);
                        }
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["SuccessMessage"] = "Expense claim created successfully!";
                    return RedirectToAction(nameof(Details), new { id = claim.Id });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error creating expense claim");
                    ModelState.AddModelError("", "Error creating expense claim. Please try again.");
                }
            }

            await PopulateExpenseClaimViewData();
            return View(claim);
        }

        // GET: ExpenseManagement/Edit/5
        public async Task<IActionResult> Edit(Guid id)
        {
            var claim = await _context.ExpenseClaims
                .Include(ec => ec.ExpenseItems)
                .FirstOrDefaultAsync(ec => ec.Id == id);

            if (claim == null)
            {
                return NotFound();
            }

            if (claim.Status != ClaimStatus.Draft)
            {
                TempData["ErrorMessage"] = "Only draft claims can be edited.";
                return RedirectToAction(nameof(Details), new { id });
            }

            await PopulateExpenseClaimViewData();
            return View(claim);
        }

        // POST: ExpenseManagement/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, ExpenseClaim claim, List<ExpenseItem> expenseItems)
        {
            if (id != claim.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    claim.ModifiedBy = GetCurrentUserId();
                    claim.ModifiedAt = DateTime.UtcNow;

                    _context.Update(claim);

                    // Update expense items
                    var existingItems = await _context.ExpenseItems
                        .Where(ei => ei.ClaimId == claim.Id)
                        .ToListAsync();

                    _context.ExpenseItems.RemoveRange(existingItems);

                    if (expenseItems != null && expenseItems.Any())
                    {
                        foreach (var item in expenseItems)
                        {
                            item.Id = Guid.NewGuid();
                            item.ClaimId = claim.Id;
                            item.CreatedBy = GetCurrentUserId();
                            item.ModifiedBy = GetCurrentUserId();

                            _context.Add(item);
                        }
                    }

                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Expense claim updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ExpenseClaimExists(claim.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Details), new { id = claim.Id });
            }

            await PopulateExpenseClaimViewData();
            return View(claim);
        }

        // POST: ExpenseManagement/Submit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(Guid id)
        {
            var claim = await _context.ExpenseClaims
                .Include(ec => ec.ExpenseItems)
                .FirstOrDefaultAsync(ec => ec.Id == id);

            if (claim == null)
            {
                return NotFound();
            }

            if (claim.Status != ClaimStatus.Draft)
            {
                TempData["ErrorMessage"] = "Only draft claims can be submitted.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Validate claim before submission
            if (!claim.ExpenseItems.Any())
            {
                TempData["ErrorMessage"] = "Cannot submit an empty expense claim.";
                return RedirectToAction(nameof(Details), new { id });
            }

            claim.Status = ClaimStatus.Submitted;
            claim.SubmissionDate = DateTime.UtcNow;
            claim.ModifiedBy = GetCurrentUserId();
            claim.ModifiedAt = DateTime.UtcNow;

            // Start approval workflow
            await StartApprovalWorkflow(claim);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Expense claim submitted for approval!";
            return RedirectToAction(nameof(Details), new { id });
        }

        #endregion

        #region 2. Expense Items Management

        // GET: ExpenseManagement/ExpenseItems/5
        public async Task<IActionResult> ExpenseItems(Guid claimId)
        {
            var claim = await _context.ExpenseClaims
                .Include(ec => ec.ExpenseItems)
                    .ThenInclude(ei => ei.ClaimCategory)
                .Include(ec => ec.ExpenseItems)
                    .ThenInclude(ei => ei.TaxCalculations)
                .FirstOrDefaultAsync(ec => ec.Id == claimId);

            if (claim == null)
            {
                return NotFound();
            }

            ViewBag.ClaimId = claimId;
            ViewBag.ClaimCategories = new SelectList(await _context.ClaimCategories.Where(cc => cc.IsActive).ToListAsync(), "Id", "Name");
            return View(claim.ExpenseItems?.ToList() ?? new List<ExpenseItem>());
        }

        // GET: ExpenseManagement/AddExpenseItem/5
        public async Task<IActionResult> AddExpenseItem(Guid claimId)
        {
            var claim = await _context.ExpenseClaims.FindAsync(claimId);
            if (claim == null)
            {
                return NotFound();
            }

            if (claim.Status != ClaimStatus.Draft)
            {
                TempData["ErrorMessage"] = "Cannot add items to a submitted claim.";
                return RedirectToAction(nameof(Details), new { id = claimId });
            }

            ViewBag.ClaimId = claimId;
            ViewBag.ClaimCategories = new SelectList(await _context.ClaimCategories.Where(cc => cc.IsActive).ToListAsync(), "Id", "Name");
            ViewBag.MileageRates = new SelectList(await _context.MileageRates.Where(mr => mr.IsActive).ToListAsync(), "Id", "Description");
            return View();
        }

        // POST: ExpenseManagement/AddExpenseItem
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddExpenseItem(ExpenseItem expenseItem)
        {
            if (ModelState.IsValid)
            {
                var claim = await _context.ExpenseClaims.FindAsync(expenseItem.ClaimId);
                if (claim?.Status != ClaimStatus.Draft)
                {
                    TempData["ErrorMessage"] = "Cannot add items to a submitted claim.";
                    return RedirectToAction(nameof(Details), new { id = expenseItem.ClaimId });
                }

                expenseItem.Id = Guid.NewGuid();
                expenseItem.CreatedBy = GetCurrentUserId();
                expenseItem.ModifiedBy = GetCurrentUserId();

                // Calculate VAT if applicable
                if (expenseItem.isVatRateApplied && expenseItem.VATRate > 0)
                {
                    expenseItem.VatAmount = expenseItem.VatAmount * (expenseItem.VATRate / 100);
                }

                _context.Add(expenseItem);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Expense item added successfully!";
                return RedirectToAction(nameof(ExpenseItems), new { claimId = expenseItem.ClaimId });
            }

            ViewBag.ClaimId = expenseItem.ClaimId;
            ViewBag.ClaimCategories = new SelectList(await _context.ClaimCategories.Where(cc => cc.IsActive).ToListAsync(), "Id", "Name");
            ViewBag.MileageRates = new SelectList(await _context.MileageRates.Where(mr => mr.IsActive).ToListAsync(), "Id", "Description");
            return View(expenseItem);
        }

        // POST: ExpenseManagement/DeleteExpenseItem/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteExpenseItem(Guid id)
        {
            var expenseItem = await _context.ExpenseItems
                .Include(ei => ei.ExpenseClaim)
                .FirstOrDefaultAsync(ei => ei.Id == id);

            if (expenseItem == null)
            {
                return NotFound();
            }

            if (expenseItem.ExpenseClaim.Status != ClaimStatus.Draft)
            {
                TempData["ErrorMessage"] = "Cannot delete items from a submitted claim.";
                return RedirectToAction(nameof(ExpenseItems), new { claimId = expenseItem.ClaimId });
            }

            var claimId = expenseItem.ClaimId;
            _context.ExpenseItems.Remove(expenseItem);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Expense item deleted successfully!";
            return RedirectToAction(nameof(ExpenseItems), new { claimId });
        }

        #endregion

        #region 3. Approval Workflow Management

        // GET: ExpenseManagement/Approvals
        public async Task<IActionResult> Approvals()
        {
            var currentUserId = GetCurrentUserId();

            var pendingApprovals = await _context.ApprovalInstances
                .Include(ai => ai.ExpenseClaim)
                    .ThenInclude(ec => ec.Employee)
                .Include(ai => ai.ApprovalLevel)
                .Include(ai => ai.Approver)
                .Where(ai => ai.ApproverId == currentUserId &&
                             ai.status == Status.Pending &&
                             ai.EntityType == "ExpenseClaim")
                .OrderBy(ai => ai.CreatedAt)
                .ToListAsync();

            return View(pendingApprovals);
        }

        // GET: ExpenseManagement/ReviewApproval/5
        public async Task<IActionResult> ReviewApproval(Guid id)
        {
            var approvalInstance = await _context.ApprovalInstances
                .Include(ai => ai.ExpenseClaim)
                    .ThenInclude(ec => ec.Employee)
                .Include(ai => ai.ExpenseClaim)
                    .ThenInclude(ec => ec.ExpenseItems)
                        .ThenInclude(ei => ei.ClaimCategory)
                .Include(ai => ai.ApprovalLevel)
                .Include(ai => ai.Approver)
                .FirstOrDefaultAsync(ai => ai.Id == id);

            if (approvalInstance == null)
            {
                return NotFound();
            }

            if (approvalInstance.ApproverId != GetCurrentUserId())
            {
                TempData["ErrorMessage"] = "You are not authorized to review this approval.";
                return RedirectToAction(nameof(Approvals));
            }

            return View(approvalInstance);
        }

        // POST: ExpenseManagement/Approve
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(Guid approvalInstanceId, string comments)
        {
            var approvalInstance = await _context.ApprovalInstances
                .Include(ai => ai.ExpenseClaim)
                .Include(ai => ai.ApprovalLevel)
                .Include(ai => ai.Workflow)
                    .ThenInclude(aw => aw.ApprovalLevels)
                .FirstOrDefaultAsync(ai => ai.Id == approvalInstanceId);

            if (approvalInstance == null)
            {
                return NotFound();
            }

            if (approvalInstance.ApproverId != GetCurrentUserId())
            {
                TempData["ErrorMessage"] = "You are not authorized to approve this request.";
                return RedirectToAction(nameof(Approvals));
            }

            approvalInstance.status = Status.Approved;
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
                // Final approval - update claim status
                approvalInstance.ExpenseClaim.Status = ClaimStatus.Approved;
                approvalInstance.ExpenseClaim.ModifiedBy = GetCurrentUserId();
                approvalInstance.ExpenseClaim.ModifiedAt = DateTime.UtcNow;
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
                    ApproverId = nextLevel.Id, // This would need logic to determine actual approver
                    status = Status.Pending,
                    CreatedBy = GetCurrentUserId(),
                    ModifiedBy = GetCurrentUserId()
                };
                _context.Add(nextApprovalInstance);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Expense claim approved successfully!";
            return RedirectToAction(nameof(Approvals));
        }

        // POST: ExpenseManagement/Reject
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(Guid approvalInstanceId, string comments)
        {
            var approvalInstance = await _context.ApprovalInstances
                .Include(ai => ai.ExpenseClaim)
                .FirstOrDefaultAsync(ai => ai.Id == approvalInstanceId);

            if (approvalInstance == null)
            {
                return NotFound();
            }

            if (approvalInstance.ApproverId != GetCurrentUserId())
            {
                TempData["ErrorMessage"] = "You are not authorized to reject this request.";
                return RedirectToAction(nameof(Approvals));
            }

            approvalInstance.status = Status.Rejected;
            approvalInstance.Comments = comments;
            approvalInstance.DecisionDate = DateTime.UtcNow;
            approvalInstance.ModifiedBy = GetCurrentUserId();
            approvalInstance.ModifiedAt = DateTime.UtcNow;

            // Update claim status
            approvalInstance.ExpenseClaim.Status = ClaimStatus.Rejected;
            approvalInstance.ExpenseClaim.ModifiedBy = GetCurrentUserId();
            approvalInstance.ExpenseClaim.ModifiedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Expense claim rejected.";
            return RedirectToAction(nameof(Approvals));
        }

        #endregion

        #region 4. Advance Request Management

        // GET: ExpenseManagement/AdvanceRequests
        public async Task<IActionResult> AdvanceRequests()
        {
            var advanceRequests = await _context.AdvanceRequests
                .Include(ar => ar.Employee)
                .Include(ar => ar.Company)
                .Include(ar => ar.Settlements)
                .Where(ar => ar.Status != ClaimStatus.Deleted)
                .OrderByDescending(ar => ar.CreatedAt)
                .ToListAsync();

            return View(advanceRequests);
        }

        // GET: ExpenseManagement/CreateAdvanceRequest
        public async Task<IActionResult> CreateAdvanceRequest()
        {
            await PopulateAdvanceRequestViewData();
            return View();
        }

        // POST: ExpenseManagement/CreateAdvanceRequest
        // POST: ExpenseManagement/CreateAdvanceRequest
        // POST: ExpenseManagement/CreateAdvanceRequest
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAdvanceRequest(AdvanceRequest advanceRequest)
        {
            if (ModelState.IsValid)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    advanceRequest.Id = Guid.NewGuid();
                    advanceRequest.RequestNumber = await GenerateAdvanceRequestNumber();
                    advanceRequest.Status = ClaimStatus.Draft;
                    advanceRequest.Currency = "ZAR"; // Default currency
                    advanceRequest.AdvanceBalance = advanceRequest.RequestAmount;
                    advanceRequest.OutstandingAmount = advanceRequest.RequestAmount;
                    advanceRequest.CreatedBy = GetCurrentUserId();
                    advanceRequest.ModifiedBy = GetCurrentUserId();

                    // Generate repayment schedule if needed
                    if (advanceRequest.NumberOfInstallments > 1)
                    {
                        advanceRequest.RepaymentSchedule = GenerateRepaymentSchedule(advanceRequest);
                    }

                    _context.Add(advanceRequest);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["SuccessMessage"] = "Advance request created successfully!";
                    return RedirectToAction(nameof(AdvanceRequestDetails), new { id = advanceRequest.Id });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error creating advance request");
                    ModelState.AddModelError("", "Error creating advance request. Please try again.");
                }
            }

            await PopulateAdvanceRequestViewData();
            return View(advanceRequest);
        }

        private string GenerateRepaymentSchedule(AdvanceRequest advanceRequest)
        {
            var schedule = new List<RepaymentInstallment>();
            var installmentAmount = advanceRequest.RequestAmount / advanceRequest.NumberOfInstallments.Value;
            var dueDate = DateTime.UtcNow;

            for (int i = 1; i <= advanceRequest.NumberOfInstallments.Value; i++)
            {
                // Calculate due date based on repayment terms
                switch (advanceRequest.RepaymentTerms)
                {
                    case "Monthly":
                        dueDate = dueDate.AddMonths(1);
                        break;
                    case "Quarterly":
                        dueDate = dueDate.AddMonths(3);
                        break;
                    default:
                        dueDate = dueDate.AddDays(30);
                        break;
                }

                schedule.Add(new RepaymentInstallment
                {
                    InstallmentNumber = i,
                    DueDate = dueDate,
                    Amount = Math.Round(installmentAmount, 2),
                    Status = "Pending"
                });
            }

            return JsonSerializer.Serialize(schedule);
        }

        // Helper class for repayment schedule
        public class RepaymentInstallment
        {
            public int InstallmentNumber { get; set; }
            public DateTime DueDate { get; set; }
            public decimal Amount { get; set; }
            public string Status { get; set; }
        }

        // GET: ExpenseManagement/AdvanceRequestDetails/5
        public async Task<IActionResult> AdvanceRequestDetails(Guid id)
        {
            var advanceRequest = await _context.AdvanceRequests
                .Include(ar => ar.Employee)
                .Include(ar => ar.Company)
                .Include(ar => ar.Settlements)
                    .ThenInclude(asr => asr.ExpenseClaim)
                .Include(ar => ar.ApprovalInstances)
                    .ThenInclude(ai => ai.Approver)
                .FirstOrDefaultAsync(ar => ar.Id == id);

            if (advanceRequest == null)
            {
                return NotFound();
            }

            return View(advanceRequest);
        }

        // POST: ExpenseManagement/SettleAdvance
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SettleAdvance(Guid advanceRequestId, Guid expenseClaimId)
        {
            var advanceRequest = await _context.AdvanceRequests
                .Include(ar => ar.Settlements)
                .FirstOrDefaultAsync(ar => ar.Id == advanceRequestId);

            var expenseClaim = await _context.ExpenseClaims
                .FirstOrDefaultAsync(ec => ec.Id == expenseClaimId);

            if (advanceRequest == null || expenseClaim == null)
            {
                return NotFound();
            }

            if (expenseClaim.Status != ClaimStatus.Approved)
            {
                TempData["ErrorMessage"] = "Only approved expense claims can be used for settlement.";
                return RedirectToAction(nameof(AdvanceRequestDetails), new { id = advanceRequestId });
            }

            var settlementAmount = Math.Min(advanceRequest.OutstandingAmount, expenseClaim.TotalAmount);

            var settlement = new AdvanceSettlement
            {
                Id = Guid.NewGuid(),
                AdvanceRequestId = advanceRequestId,
                ExpenseClaimId = expenseClaimId,
                SettlementAmount = settlementAmount,
                SettlementDate = DateTime.UtcNow,
                CreatedBy = GetCurrentUserId(),
                ModifiedBy = GetCurrentUserId()
            };

            _context.Add(settlement);

            // Update advance request outstanding amount
            advanceRequest.OutstandingAmount -= settlementAmount;
            advanceRequest.ModifiedBy = GetCurrentUserId();
            advanceRequest.ModifiedAt = DateTime.UtcNow;

            if (advanceRequest.OutstandingAmount <= 0)
            {
                advanceRequest.Status = ClaimStatus.Settled;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Advance settled successfully with amount: R {settlementAmount:N2}";
            return RedirectToAction(nameof(AdvanceRequestDetails), new { id = advanceRequestId });
        }

        #endregion

        #region 5. Analytics and Reporting

        // GET: ExpenseManagement/Analytics
       // GET: ExpenseManagement/Analytics
public async Task<IActionResult> Analytics()
{
    var analytics = new ExpenseAnalyticsViewModel
    {
        TotalClaims = await _context.ExpenseClaims.CountAsync(),
        TotalAmount = await _context.ExpenseClaims.SumAsync(ec => ec.TotalAmount),
        PendingApprovals = await _context.ExpenseClaims.CountAsync(ec => ec.Status == ClaimStatus.Submitted),
        AverageProcessingTime = await CalculateAverageProcessingTime()
    };

    // Category-wise spending
    analytics.CategorySpending = await _context.ExpenseItems
        .Include(ei => ei.ClaimCategory)
        .GroupBy(ei => ei.ClaimCategory.Name)
        .Select(g => new CategorySpending
        {
            Category = g.Key,
            Amount = g.Sum(ei => ei.Amount),
            Count = g.Count()
        })
        .ToListAsync();

    // Monthly trends
    analytics.MonthlyTrends = await _context.ExpenseClaims
        .Where(ec => ec.CreatedAt >= DateTime.UtcNow.AddMonths(-12))
        .GroupBy(ec => new { ec.CreatedAt.Year, ec.CreatedAt.Month })
        .Select(g => new MonthlyTrend
        {
            Year = g.Key.Year,
            Month = g.Key.Month,
            Amount = g.Sum(ec => ec.TotalAmount),
            Count = g.Count()
        })
        .OrderBy(mt => mt.Year).ThenBy(mt => mt.Month)
        .ToListAsync();

    // Status distribution
    analytics.StatusDistribution = new StatusDistribution
    {
        Draft = await _context.ExpenseClaims.CountAsync(ec => ec.Status == ClaimStatus.Draft),
        Submitted = await _context.ExpenseClaims.CountAsync(ec => ec.Status == ClaimStatus.Submitted),
        Approved = await _context.ExpenseClaims.CountAsync(ec => ec.Status == ClaimStatus.Approved),
        Rejected = await _context.ExpenseClaims.CountAsync(ec => ec.Status == ClaimStatus.Rejected),
        Paid = await _context.ExpenseClaims.CountAsync(ec => ec.Status == ClaimStatus.Paid),
        Settled = await _context.ExpenseClaims.CountAsync(ec => ec.Status == ClaimStatus.Settled)
    };

    return View(analytics);
}

        #endregion

        #region Helper Methods

        private bool ExpenseClaimExists(Guid id)
        {
            return _context.ExpenseClaims.Any(ec => ec.Id == id);
        }

        private async Task<string> GenerateClaimNumber()
        {
            var lastClaim = await _context.ExpenseClaims
                .OrderByDescending(ec => ec.ClaimNumber)
                .FirstOrDefaultAsync();

            if (lastClaim == null || string.IsNullOrEmpty(lastClaim.ClaimNumber))
            {
                return $"ECL-{DateTime.Now:yyyyMMdd}-0001";
            }

            var numberPart = lastClaim.ClaimNumber.Split('-').Last();
            if (int.TryParse(numberPart, out int lastNumber))
            {
                return $"ECL-{DateTime.Now:yyyyMMdd}-{(lastNumber + 1).ToString("D4")}";
            }

            return $"ECL-{DateTime.Now:yyyyMMddHHmmss}";
        }

        private async Task<string> GenerateAdvanceRequestNumber()
        {
            var lastRequest = await _context.AdvanceRequests
                .OrderByDescending(ar => ar.RequestNumber)
                .FirstOrDefaultAsync();

            if (lastRequest == null || string.IsNullOrEmpty(lastRequest.RequestNumber))
            {
                return $"ADV-{DateTime.Now:yyyyMMdd}-0001";
            }

            var numberPart = lastRequest.RequestNumber.Split('-').Last();
            if (int.TryParse(numberPart, out int lastNumber))
            {
                return $"ADV-{DateTime.Now:yyyyMMdd}-{(lastNumber + 1).ToString("D4")}";
            }

            return $"ADV-{DateTime.Now:yyyyMMddHHmmss}";
        }

        private async Task StartApprovalWorkflow(ExpenseClaim claim)
        {
            // Get the appropriate workflow based on company, amount, etc.
            var workflow = await _context.ApprovalWorkflows
                .Include(aw => aw.ApprovalLevels)
                .Where(aw => aw.CompanyId == claim.CompanyId && aw.IsActive)
                .OrderBy(aw => aw.priority)
                .FirstOrDefaultAsync();

            if (workflow == null)
            {
                // Use default workflow
                workflow = await _context.ApprovalWorkflows
                    .Include(aw => aw.ApprovalLevels)
                    .Where(aw => aw.IsDefault && aw.IsActive)
                    .FirstOrDefaultAsync();
            }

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
                        EntityId = claim.Id,
                        EntityType = "ExpenseClaim",
                        ApproverId = firstLevel.Id, // This would need logic to determine actual approver
                        status = Status.Pending,
                        CreatedBy = GetCurrentUserId(),
                        ModifiedBy = GetCurrentUserId()
                    };
                    _context.Add(approvalInstance);
                }
            }
        }

        private async Task StartAdvanceApprovalWorkflow(AdvanceRequest advanceRequest)
        {
            var workflow = await _context.ApprovalWorkflows
                .Include(aw => aw.ApprovalLevels)
                .Where(aw => aw.CompanyId == advanceRequest.CompanyId &&
                            aw.WorkflowType == "AdvanceRequest" &&
                            aw.IsActive)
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
                        EntityId = advanceRequest.Id,
                        EntityType = "AdvanceRequest",
                        ApproverId = firstLevel.Id,
                        status = Status.Pending,
                        CreatedBy = GetCurrentUserId(),
                        ModifiedBy = GetCurrentUserId()
                    };
                    _context.Add(approvalInstance);
                }
            }
        }

        private async Task<double> CalculateAverageProcessingTime()
        {
            var validStatuses = new List<ClaimStatus>
    {
        ClaimStatus.Approved,
        ClaimStatus.Rejected,
        ClaimStatus.Paid
    };

            var processedClaims = await _context.ExpenseClaims
                .Where(ec => validStatuses.Contains(ec.Status) &&
                            ec.SubmissionDate.HasValue)
                .ToListAsync();

            if (!processedClaims.Any()) return 0;

            var totalHours = processedClaims
                .Where(ec => ec.ModifiedAt.HasValue)
                .Average(ec => (ec.ModifiedAt.Value - ec.SubmissionDate.Value).TotalHours);

            return totalHours;
        }

        private async Task PopulateExpenseClaimViewData()
        {
            ViewBag.Employees = new SelectList(await _context.Employees.Where(e => e.Status == EmployeeStatus.Active).ToListAsync(), "Id", "FullName");
            ViewBag.Companies = new SelectList(await _context.Companies.Where(c => c.Status == Status.Active).ToListAsync(), "Id", "LegalName");
            ViewBag.ClaimCategories = new SelectList(await _context.ClaimCategories.Where(cc => cc.IsActive).ToListAsync(), "Id", "Name");
        }

        private async Task PopulateAdvanceRequestViewData()
        {
            ViewBag.Employees = new SelectList(await _context.Employees.Where(e => e.Status == EmployeeStatus.Active).ToListAsync(), "Id", "FullName");
            ViewBag.Companies = new SelectList(await _context.Companies.Where(c => c.Status == Status.Active).ToListAsync(), "Id", "LegalName");
        }

        private Guid GetCurrentUserId()
        {
            // Implement your logic to get current user ID
            return Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());
        }

        #endregion
    }

    #region View Models
    public class ExpenseAnalyticsViewModel
    {
        public int TotalClaims { get; set; }
        public decimal TotalAmount { get; set; }
        public int PendingApprovals { get; set; }
        public double AverageProcessingTime { get; set; }
        public List<CategorySpending> CategorySpending { get; set; } = new();
        public List<MonthlyTrend> MonthlyTrends { get; set; } = new();
        public List<EmployeeSpending> TopEmployees { get; set; } = new();
        public StatusDistribution StatusDistribution { get; set; } = new();
    }

    public class CategorySpending
    {
        public string Category { get; set; }
        public decimal Amount { get; set; }
        public int Count { get; set; }
    }

    public class MonthlyTrend
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public decimal Amount { get; set; }
        public int Count { get; set; }
    }

    public class EmployeeSpending
    {
        public string EmployeeName { get; set; }
        public decimal TotalAmount { get; set; }
        public int ClaimCount { get; set; }
    }

    public class StatusDistribution
    {
        public int Draft { get; set; }
        public int Submitted { get; set; }
        public int Approved { get; set; }
        public int Rejected { get; set; }
        public int Paid { get; set; }
        public int Settled { get; set; }
    }

   
    public class CreateExpenseClaimRequest
    {
        [Required]
        public Guid EmployeeId { get; set; }

        [Required]
        public Guid CompanyId { get; set; }

        [Required]
        public string Purpose { get; set; }

        public string BusinessPurpose { get; set; }

        [Required]
        public DateTime ClaimDate { get; set; }

        [Required]
        public string Currency { get; set; } = "ZAR";

        public List<ExpenseItemRequest> ExpenseItems { get; set; } = new();
    }

    public class ExpenseItemRequest
    {
        [Required]
        public Guid ClaimCategoryId { get; set; }

        [Required]
        public DateTime ExpenseDate { get; set; }

        [Required]
        public string Description { get; set; }

        [Required]
        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }

        public bool IsVATApplicable { get; set; }
        public decimal VATRate { get; set; }
        public string Attendees { get; set; }
        public decimal? Distance { get; set; }
        public Guid? MileageRateId { get; set; }
        public IFormFile Receipt { get; set; }
    }

    #endregion
}