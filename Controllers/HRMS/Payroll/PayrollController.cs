using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.HRMS;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Sybil_MargretERP.Controllers.HRMS.Payroll
{
    public class PayrollController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<PayrollController> _logger;

        public PayrollController(ApplicationDbContext context, ILogger<PayrollController> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region 1. Final Settlements Management

        // GET: Payroll/FinalSettlements
        public async Task<IActionResult> FinalSettlements()
        {
            var settlements = await _context.FnfCalculations
                .Include(fnf => fnf.Resignation)
                    .ThenInclude(r => r.Employee)
                .Include(fnf => fnf.BankDetails)
                .OrderByDescending(fnf => fnf.CreatedAt)
                .ToListAsync();

            return View(settlements);
        }

        // GET: Payroll/CreateFinalSettlement
        public async Task<IActionResult> CreateFinalSettlement()
        {
            await PopulateFinalSettlementViewData();
            return View();
        }

        // POST: Payroll/CreateFinalSettlement
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFinalSettlement(FnfCalculation fnfCalculation)
        {
            if (ModelState.IsValid)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    fnfCalculation.Id = Guid.NewGuid();
                    fnfCalculation.CalculationDate = DateTime.UtcNow;
                    fnfCalculation.Status = "Pending";
                    fnfCalculation.CreatedBy = GetCurrentUserId();
                    fnfCalculation.ModifiedBy = GetCurrentUserId();

                    // Calculate settlement components
                    await CalculateSettlementComponents(fnfCalculation);

                    _context.Add(fnfCalculation);

                    // Create accounting entries
                    await CreateAccountingEntries(fnfCalculation);

                    // Start approval workflow
                    await StartFnfApprovalWorkflow(fnfCalculation);

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["SuccessMessage"] = "Final settlement calculation created successfully!";
                    return RedirectToAction(nameof(FinalSettlementDetails), new { id = fnfCalculation.Id });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error creating final settlement");
                    ModelState.AddModelError("", "Error creating final settlement. Please try again.");
                }
            }

            await PopulateFinalSettlementViewData();
            return View(fnfCalculation);
        }

        // GET: Payroll/FinalSettlementDetails/5
        public async Task<IActionResult> FinalSettlementDetails(Guid id)
        {
            var settlement = await _context.FnfCalculations
                .Include(fnf => fnf.Resignation)
                    .ThenInclude(r => r.Employee)
                .Include(fnf => fnf.BankDetails)
                .FirstOrDefaultAsync(fnf => fnf.Id == id);

            if (settlement == null)
            {
                return NotFound();
            }

            // Load related accounting entries
            var accountingEntries = await _context.AccountingEntries
                .Where(ae => ae.ReferenceEntity == "FnfCalculation" && ae.ReferenceId == id)
                .ToListAsync();

            // Load approval instances
            var approvalInstances = await _context.ApprovalInstances
                .Include(ai => ai.Approver)
                .Where(ai => ai.EntityType == "FnfCalculation" && ai.EntityId == id)
                .ToListAsync();

            ViewBag.AccountingEntries = accountingEntries;
            ViewBag.ApprovalInstances = approvalInstances;

            return View(settlement);
        }

        // POST: Payroll/ApproveFinalSettlement/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveFinalSettlement(Guid id)
        {
            var settlement = await _context.FnfCalculations
                .FirstOrDefaultAsync(fnf => fnf.Id == id);

            if (settlement == null)
            {
                return NotFound();
            }

            settlement.Status = "Approved";
            settlement.ModifiedBy = GetCurrentUserId();
            settlement.ModifiedAt = DateTime.UtcNow;

            // Update approval instances
            var approvalInstances = await _context.ApprovalInstances
                .Where(ai => ai.EntityType == "FnfCalculation" && ai.EntityId == id && ai.status == Status.Pending)
                .ToListAsync();

            foreach (var approval in approvalInstances)
            {
                approval.status = Status.Approved;
                approval.DecisionDate = DateTime.UtcNow;
                approval.ModifiedBy = GetCurrentUserId();
                approval.ModifiedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Final settlement approved successfully!";
            return RedirectToAction(nameof(FinalSettlementDetails), new { id });
        }

        #endregion

        #region 2. Reimbursement Management

        // GET: Payroll/Reimbursements
        public async Task<IActionResult> Reimbursements()
        {
            var reimbursements = await _context.ExpenseClaims
                .Include(ec => ec.Employee)
                .Include(ec => ec.Company)
                .Include(ec => ec.ExpenseItems)
                    .ThenInclude(ei => ei.TaxCalculations)
                .Where(ec => ec.PaymentMode == "Payroll" &&
                            ec.Status == ClaimStatus.Approved)
                .OrderByDescending(ec => ec.CreatedAt)
                .ToListAsync();

            return View(reimbursements);
        }

        // POST: Payroll/ProcessReimbursement/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessReimbursement(Guid id)
        {
            var expenseClaim = await _context.ExpenseClaims
                .Include(ec => ec.ExpenseItems)
                    .ThenInclude(ei => ei.TaxCalculations)
                .FirstOrDefaultAsync(ec => ec.Id == id);

            if (expenseClaim == null)
            {
                return NotFound();
            }

            if (expenseClaim.PaymentMode != "Payroll")
            {
                TempData["ErrorMessage"] = "Only payroll-routed reimbursements can be processed here.";
                return RedirectToAction(nameof(Reimbursements));
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Create accounting entries
                await CreateReimbursementAccountingEntries(expenseClaim);

                // Update claim status
                expenseClaim.Status = ClaimStatus.Paid;
                expenseClaim.ModifiedBy = GetCurrentUserId();
                expenseClaim.ModifiedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Reimbursement processed through payroll successfully!";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error processing reimbursement {ClaimId}", id);
                TempData["ErrorMessage"] = "Error processing reimbursement. Please try again.";
            }

            return RedirectToAction(nameof(Reimbursements));
        }

        // GET: Payroll/ReimbursementBatch
        public async Task<IActionResult> ReimbursementBatch()
        {
            var pendingReimbursements = await _context.ExpenseClaims
                .Include(ec => ec.Employee)
                .Include(ec => ec.Company)
                .Where(ec => ec.PaymentMode == "Payroll" &&
                            ec.Status == ClaimStatus.Approved)
                .ToListAsync();

            var batch = new ReimbursementBatchViewModel
            {
                Reimbursements = pendingReimbursements,
                TotalAmount = pendingReimbursements.Sum(ec => ec.TotalAmount),
                TotalCount = pendingReimbursements.Count,
                BatchDate = DateTime.UtcNow
            };

            return View(batch);
        }

        // POST: Payroll/ProcessReimbursementBatch
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessReimbursementBatch()
        {
            var pendingReimbursements = await _context.ExpenseClaims
                .Include(ec => ec.ExpenseItems)
                    .ThenInclude(ei => ei.TaxCalculations)
                .Where(ec => ec.PaymentMode == "Payroll" &&
                            ec.Status == ClaimStatus.Approved)
                .ToListAsync();

            if (!pendingReimbursements.Any())
            {
                TempData["ErrorMessage"] = "No pending reimbursements to process.";
                return RedirectToAction(nameof(ReimbursementBatch));
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                foreach (var claim in pendingReimbursements)
                {
                    await CreateReimbursementAccountingEntries(claim);
                    claim.Status = ClaimStatus.Paid;
                    claim.ModifiedBy = GetCurrentUserId();
                    claim.ModifiedAt = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = $"Successfully processed {pendingReimbursements.Count} reimbursements through payroll!";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error processing reimbursement batch");
                TempData["ErrorMessage"] = "Error processing reimbursement batch. Please try again.";
            }

            return RedirectToAction(nameof(Reimbursements));
        }

        #endregion

        #region 3. Payroll Data Exports

        // GET: Payroll/DataExports
        public async Task<IActionResult> DataExports()
        {
            var exports = new PayrollExportsViewModel
            {
                ExportDate = DateTime.UtcNow
            };

            return View(exports);
        }

        // POST: Payroll/GeneratePayrollExport
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GeneratePayrollExport(PayrollExportRequest request)
        {
            try
            {
                var exportData = await GeneratePayrollExportData(request);

                if (request.ExportFormat == "JSON")
                {
                    var jsonData = JsonSerializer.Serialize(exportData, new JsonSerializerOptions { WriteIndented = true });
                    var fileName = $"payroll-export-{DateTime.Now:yyyyMMdd-HHmmss}.json";
                    return File(System.Text.Encoding.UTF8.GetBytes(jsonData), "application/json", fileName);
                }
                else // CSV
                {
                    var csvData = ConvertToCsv(exportData);
                    var fileName = $"payroll-export-{DateTime.Now:yyyyMMdd-HHmmss}.csv";
                    return File(System.Text.Encoding.UTF8.GetBytes(csvData), "text/csv", fileName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating payroll export");
                TempData["ErrorMessage"] = "Error generating payroll export. Please try again.";
                return RedirectToAction(nameof(DataExports));
            }
        }

        // GET: Payroll/ExternalPayrollFeeds
        public async Task<IActionResult> ExternalPayrollFeeds()
        {
            var feeds = new ExternalPayrollFeedsViewModel
            {
                LastExportDate = await GetLastExportDate(),
                EmployeeCount = await _context.Employees.CountAsync(e => e.Status == EmployeeStatus.Active),
                PendingPromotions = await _context.Promotions.CountAsync(p => p.Status == WorkflowStatus.Approved && p.EffectiveDate <= DateTime.UtcNow),
                PendingTransfers = await _context.Transfers.CountAsync(t => t.Status == WorkflowStatus.Approved && t.EffectiveDate <= DateTime.UtcNow)
            };

            return View(feeds);
        }

        #endregion

        #region 4. Payroll Approvals and Escalations

        // GET: Payroll/PendingApprovals
        public async Task<IActionResult> PendingApprovals()
        {
            var currentUserId = GetCurrentUserId();

            var pendingApprovals = await _context.ApprovalInstances
                .Include(ai => ai.ApprovalLevel)
                .Include(ai => ai.Approver)
                .Where(ai => ai.ApproverId == currentUserId &&
                             ai.status == Status.Pending &&
                             (ai.EntityType == "FnfCalculation" || ai.EntityType == "ExpenseClaim"))
                .OrderBy(ai => ai.CreatedAt)
                .ToListAsync();

            return View(pendingApprovals);
        }

        // GET: Payroll/ApprovalWorkflows
        public async Task<IActionResult> ApprovalWorkflows()
        {
            var workflows = await _context.ApprovalWorkflows
                .Include(aw => aw.ApprovalLevels)
                .Include(aw => aw.ApprovalInstances)
                .Where(aw => aw.WorkflowType == "FnfCalculation" || aw.WorkflowType == "ExpenseClaim")
                .OrderBy(aw => aw.Name)
                .ToListAsync();

            return View(workflows);
        }

        // POST: Payroll/EscalateApproval/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EscalateApproval(Guid approvalInstanceId)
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

            // Create automated reminder for escalation
            var reminder = new AutomatedReminder
            {
                Id = Guid.NewGuid(),
                TemplateId = await GetEscalationTemplateId(),
                EntityType = approvalInstance.EntityType,
                EntityId = approvalInstance.EntityId,
                RecipientId = approvalInstance.ApproverId,
                ScheduledAt = DateTime.UtcNow,
                DeliveryStatus = DeliveryStatus.Scheduled,
                Payload = JsonSerializer.Serialize(new { ApprovalInstanceId = approvalInstance.Id }),
                CreatedBy = GetCurrentUserId(),
                ModifiedBy = GetCurrentUserId()
            };

            _context.Add(reminder);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Approval escalation initiated successfully!";
            return RedirectToAction(nameof(PendingApprovals));
        }

        #endregion

        #region 5. Payroll Tax and Reporting

        // GET: Payroll/TaxReports
        public async Task<IActionResult> TaxReports()
        {
            var taxReports = new TaxReportsViewModel
            {
                TaxPeriod = DateTime.UtcNow,
                FnfTaxRecords = await _context.FnfCalculations
                    .Include(fnf => fnf.Resignation)  // Include Resignation
                        .ThenInclude(r => r.Employee) // Include Employee
                    .Where(fnf => (fnf.TaxDeducted ?? 0) > 0 &&
                                 fnf.CalculationDate.Month == DateTime.UtcNow.Month &&
                                 fnf.CalculationDate.Year == DateTime.UtcNow.Year)
                    .ToListAsync(),
                ReimbursementTaxRecords = await _context.TaxCalculations
                    .Include(tc => tc.ExpenseItem)  // Include ExpenseItem
                        .ThenInclude(ei => ei.ExpenseClaim)  // Include ExpenseClaim
                            .ThenInclude(ec => ec.Employee)  // Include Employee from ExpenseClaim
                    .Include(tc => tc.ExpenseItem)  // Include ExpenseItem again for ClaimCategory
                        .ThenInclude(ei => ei.ClaimCategory)  // Include ClaimCategory
                    .Where(tc => tc.ExpenseItem.ExpenseClaim.PaymentMode == "Payroll" &&
                                tc.CreatedAt.Month == DateTime.UtcNow.Month &&
                                tc.CreatedAt.Year == DateTime.UtcNow.Year)
                    .ToListAsync()
            };

            return View(taxReports);
        }
        public class EMP201GenerationRequest
        {
            public string TaxPeriod { get; set; }
            public string ReportFormat { get; set; }
            public bool IncludePAYE { get; set; } = true;
            public bool IncludeUIF { get; set; } = true;
            public bool IncludeSDL { get; set; } = true;
            public bool IncludeETI { get; set; } = true;
        }
        public async Task<IActionResult> VATReport()
        {
            var vatReport = await _context.TaxCalculations
                .Include(tc => tc.ExpenseItem)
                    .ThenInclude(ei => ei.ExpenseClaim)
                .Include(tc => tc.ExpenseItem)
                    .ThenInclude(ei => ei.ClaimCategory)
                .Where(tc => tc.VATRate > 0 &&
                            tc.CreatedAt.Month == DateTime.UtcNow.Month &&
                            tc.CreatedAt.Year == DateTime.UtcNow.Year)
                .ToListAsync();

            return View(vatReport);
        }

        #endregion

        #region 6. Supporting Documents Management

        // GET: Payroll/SupportingDocuments/5
        public async Task<IActionResult> SupportingDocuments(Guid id, string entityType)
        {
            List<EmployeeDocument> documents = new();

            if (entityType == "FnfCalculation")
            {
                var settlement = await _context.FnfCalculations
                    .Include(fnf => fnf.Resignation)
                        .ThenInclude(r => r.Employee)
                    .FirstOrDefaultAsync(fnf => fnf.Id == id);

                if (settlement != null)
                {
                    ViewBag.Entity = settlement;
                    // Get related documents for the employee
                    documents = await _context.EmployeeDocuments
                        .Include(ed => ed.DocumentType)
                        .Where(ed => ed.EmployeeId == settlement.Resignation.EmployeeId)
                        .ToListAsync();
                }
            }
            else if (entityType == "ExpenseClaim")
            {
                var claim = await _context.ExpenseClaims
                    .Include(ec => ec.Employee)
                    .Include(ec => ec.ExpenseItems)
                        .ThenInclude(ei => ei.Document)
                    .FirstOrDefaultAsync(ec => ec.Id == id);

                if (claim != null)
                {
                    ViewBag.Entity = claim;
                    documents = claim.ExpenseItems
                        .Where(ei => ei.Document != null)
                        .Select(ei => ei.Document)
                        .ToList();
                }
            }

            ViewBag.EntityType = entityType;
            ViewBag.EntityId = id;
            return View(documents);
        }

        #endregion

        #region Helper Methods

        private async Task CalculateSettlementComponents(FnfCalculation fnfCalculation)
        {
            var resignation = await _context.EmployeeResignations
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.Id == fnfCalculation.ResignationId);

            if (resignation == null) return;

            var employee = resignation.Employee;

            // Calculate notice pay (simplified calculation)
            fnfCalculation.NoticePay = CalculateNoticePay(employee);

            // Calculate leave encashment
            fnfCalculation.LeaveEncashment = await CalculateLeaveEncashment(employee.Id);

            // Calculate other components
            fnfCalculation.Gratuity = CalculateGratuity(employee);
            fnfCalculation.OtherDues = CalculateOtherDues(employee);

            // Calculate deductions - these properties have internal set, so we need to use reflection or fix the entity
            SetLoanRecovery(fnfCalculation, await CalculateLoanRecovery(employee.Id));
            SetOtherDeductions(fnfCalculation, CalculateOtherDeductions(employee));

            // Calculate tax
            fnfCalculation.TaxDeducted = CalculateTax(fnfCalculation);

            // Calculate net payable - use GetValueOrDefault() for nullable decimals
            var totalEarnings = (fnfCalculation.NoticePay ?? 0) +
                               (fnfCalculation.LeaveEncashment ?? 0) +
                               (fnfCalculation.Gratuity ?? 0) +
                               (fnfCalculation.OtherDues ?? 0) +
                               fnfCalculation.BonusProrated;

            var totalDeductions = fnfCalculation.LoanRecovery +
                                 fnfCalculation.OtherDeductions +
                                 (fnfCalculation.TaxDeducted ?? 0) +
                                 fnfCalculation.Deductions +
                                 fnfCalculation.LoansOutstanding +
                                 fnfCalculation.AdvanceRecovery +
                                 fnfCalculation.OtherAdjustments;

            fnfCalculation.NetPayable = totalEarnings - totalDeductions;

            // Store calculation details as JSON
            fnfCalculation.CalculationDetails = JsonSerializer.Serialize(new
            {
                CalculationDate = DateTime.UtcNow,
                EmployeeId = employee.Id,
                Components = new
                {
                    NoticePay = fnfCalculation.NoticePay,
                    LeaveEncashment = fnfCalculation.LeaveEncashment,
                    Gratuity = fnfCalculation.Gratuity,
                    OtherDues = fnfCalculation.OtherDues,
                    BonusProrated = fnfCalculation.BonusProrated,
                    LoanRecovery = fnfCalculation.LoanRecovery,
                    OtherDeductions = fnfCalculation.OtherDeductions,
                    TaxDeducted = fnfCalculation.TaxDeducted,
                    Deductions = fnfCalculation.Deductions,
                    LoansOutstanding = fnfCalculation.LoansOutstanding,
                    AdvanceRecovery = fnfCalculation.AdvanceRecovery,
                    OtherAdjustments = fnfCalculation.OtherAdjustments
                },
                Totals = new
                {
                    TotalEarnings = totalEarnings,
                    TotalDeductions = totalDeductions,
                    NetPayable = fnfCalculation.NetPayable
                }
            });
        }

        private decimal? CalculateNoticePay(Employee employee)
        {
            // Simplified notice pay calculation
            // In practice, this would use the employee's salary and notice period
            return 10000m; // Placeholder
        }

        private async Task<decimal?> CalculateLeaveEncashment(Guid employeeId)
        {
            var leaveBalances = await _context.LeaveBalances
                .Include(lb => lb.LeaveType)
                .Where(lb => lb.EmployeeId == employeeId)
                .SumAsync(lb => lb.CurrentBalance);

            // Simplified calculation - in practice, use daily rate and leave balance
            return leaveBalances * 500m; // Placeholder daily rate
        }

        private decimal? CalculateGratuity(Employee employee)
        {
            // Simplified gratuity calculation
            // In practice, this would use years of service and final salary
            return 5000m; // Placeholder
        }

        private decimal? CalculateOtherDues(Employee employee)
        {
            // Calculate other dues like bonus, incentives, etc.
            return 2000m; // Placeholder
        }

        private async Task<decimal> CalculateLoanRecovery(Guid employeeId)
        {
            // Calculate outstanding loans
            var outstandingLoans = await _context.AdvanceRequests
                .Where(ar => ar.EmployeeId == employeeId && ar.OutstandingAmount > 0)
                .SumAsync(ar => ar.OutstandingAmount);

            return outstandingLoans;
        }

        private decimal CalculateOtherDeductions(Employee employee)
        {
            // Calculate other deductions like unpaid leave, damages, etc.
            return 1000m; // Placeholder
        }

        private decimal? CalculateTax(FnfCalculation fnfCalculation)
        {
            // Simplified tax calculation
            // In practice, this would use SARS tax tables and the total taxable amount
            var taxableAmount = (fnfCalculation.NoticePay ?? 0) +
                               (fnfCalculation.LeaveEncashment ?? 0) +
                               (fnfCalculation.Gratuity ?? 0) +
                               (fnfCalculation.OtherDues ?? 0) +
                               fnfCalculation.BonusProrated;

            return taxableAmount * 0.18m; // Placeholder 18% tax rate
        }

        // Helper methods to set internal properties using reflection
        private void SetLoanRecovery(FnfCalculation fnfCalculation, decimal value)
        {
            var property = typeof(FnfCalculation).GetProperty("LoanRecovery");
            if (property != null && property.CanWrite)
            {
                property.SetValue(fnfCalculation, value);
            }
        }

        private void SetOtherDeductions(FnfCalculation fnfCalculation, decimal value)
        {
            var property = typeof(FnfCalculation).GetProperty("OtherDeductions");
            if (property != null && property.CanWrite)
            {
                property.SetValue(fnfCalculation, value);
            }
        }

        private async Task CreateAccountingEntries(FnfCalculation fnfCalculation)
        {
            var accountingEntry = new AccountingEntry
            {
                Id = Guid.NewGuid(),
                ReferenceEntity = "FnfCalculation",
                ReferenceId = fnfCalculation.Id,
                EntryDate = DateTime.UtcNow,
                Amount = fnfCalculation.NetPayable,
                Currency = "ZAR",
                Description = $"Final settlement for employee resignation {fnfCalculation.ResignationId}",
                Status = "Posted",
                CreatedBy = GetCurrentUserId(),
                ModifiedBy = GetCurrentUserId()
            };

            _context.AccountingEntries.Add(accountingEntry);
        }

        private async Task CreateReimbursementAccountingEntries(ExpenseClaim claim)
        {
            var accountingEntry = new AccountingEntry
            {
                Id = Guid.NewGuid(),
                ReferenceEntity = "ExpenseClaim",
                ReferenceId = claim.Id,
                EntryDate = DateTime.UtcNow,
                Amount = claim.TotalAmount,
                Currency = claim.Currency,
                Description = $"Reimbursement through payroll: {claim.Purpose}",
                Status = "Posted",
                CreatedBy = GetCurrentUserId(),
                ModifiedBy = GetCurrentUserId()
            };

            _context.AccountingEntries.Add(accountingEntry);
        }

        private async Task StartFnfApprovalWorkflow(FnfCalculation fnfCalculation)
        {
            var workflow = await _context.ApprovalWorkflows
                .Include(aw => aw.ApprovalLevels)
                .Where(aw => aw.WorkflowType == "FnfCalculation" && aw.IsActive)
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
                        EntityType = "FnfCalculation",
                        EntityId = fnfCalculation.Id,
                        ApproverId = firstLevel.ApproverRoleId,
                        status = Status.Pending,
                        CreatedBy = GetCurrentUserId(),
                        ModifiedBy = GetCurrentUserId()
                    };
                    _context.Add(approvalInstance);
                }
            }
        }

        private async Task<PayrollExportData> GeneratePayrollExportData(PayrollExportRequest request)
        {
            var exportData = new PayrollExportData
            {
                GeneratedAt = DateTime.UtcNow,
                Period = request.ExportPeriod
            };

            // Add promotions data
            if (request.IncludePromotions)
            {
                exportData.Promotions = await _context.Promotions
                    .Include(p => p.Employee)
                    .Include(p => p.NewDesignation)
                    .Include(p => p.NewDepartment)
                    .Where(p => p.Status == WorkflowStatus.Approved &&
                               p.EffectiveDate <= DateTime.UtcNow)
                    .Select(p => new PromotionExport
                    {
                        EmployeeNumber = p.Employee.EmployeeNumber,
                        EffectiveDate = p.EffectiveDate,
                        NewDesignation = p.NewDesignation.Name,
                        NewDepartment = p.NewDepartment.Name,
                        SalaryChange = p.SalaryChange
                    })
                    .ToListAsync();
            }

            // Add transfers data
            if (request.IncludeTransfers)
            {
                exportData.Transfers = await _context.Transfers
                    .Include(t => t.Employee)
                    .Include(t => t.NewDepartment)
                    .Include(t => t.NewLocation)
                    .Where(t => t.Status == WorkflowStatus.Approved &&
                               t.EffectiveDate <= DateTime.UtcNow)
                    .Select(t => new TransferExport
                    {
                        EmployeeNumber = t.Employee.EmployeeNumber,
                        EffectiveDate = (DateTime)t.EffectiveDate,
                        NewDepartment = t.NewDepartment.Name,
                        NewLocation = t.NewLocation.Name
                    })
                    .ToListAsync();
            }

            // Add leave balances data
            if (request.IncludeLeaveBalances)
            {
                exportData.LeaveBalances = await _context.LeaveBalances
                    .Include(lb => lb.Employee)
                    .Include(lb => lb.LeaveType)
                    .Where(lb => lb.Employee.Status == EmployeeStatus.Active)
                    .Select(lb => new LeaveBalanceExport
                    {
                        EmployeeNumber = lb.Employee.EmployeeNumber,
                        LeaveType = lb.LeaveType.Name,
                        CurrentBalance = lb.CurrentBalance
                    })
                    .ToListAsync();
            }

            return exportData;
        }

        private string ConvertToCsv(PayrollExportData exportData)
        {
            var csvLines = new List<string>();

            // Add promotions
            if (exportData.Promotions.Any())
            {
                csvLines.Add("Promotions");
                csvLines.Add("EmployeeNumber,EffectiveDate,NewDesignation,NewDepartment,SalaryChange");
                foreach (var promo in exportData.Promotions)
                {
                    csvLines.Add($"{promo.EmployeeNumber},{promo.EffectiveDate:yyyy-MM-dd},{promo.NewDesignation},{promo.NewDepartment},{promo.SalaryChange}");
                }
                csvLines.Add("");
            }

            // Add transfers
            if (exportData.Transfers.Any())
            {
                csvLines.Add("Transfers");
                csvLines.Add("EmployeeNumber,EffectiveDate,NewDepartment,NewLocation");
                foreach (var transfer in exportData.Transfers)
                {
                    csvLines.Add($"{transfer.EmployeeNumber},{transfer.EffectiveDate:yyyy-MM-dd},{transfer.NewDepartment},{transfer.NewLocation}");
                }
                csvLines.Add("");
            }

            // Add leave balances
            if (exportData.LeaveBalances.Any())
            {
                csvLines.Add("LeaveBalances");
                csvLines.Add("EmployeeNumber,LeaveType,CurrentBalance");
                foreach (var balance in exportData.LeaveBalances)
                {
                    csvLines.Add($"{balance.EmployeeNumber},{balance.LeaveType},{balance.CurrentBalance}");
                }
            }

            return string.Join(Environment.NewLine, csvLines);
        }

        public async Task<IActionResult> GenerateEMP201()
        {
            try
            {
                var emp201Data = await GenerateEMP201Data();
                var jsonData = JsonSerializer.Serialize(emp201Data, new JsonSerializerOptions { WriteIndented = true });
                var fileName = $"EMP201-{DateTime.Now:yyyyMM}.json";
                return File(System.Text.Encoding.UTF8.GetBytes(jsonData), "application/json", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating EMP201 report");
                TempData["ErrorMessage"] = "Error generating EMP201 report. Please try again.";
                return RedirectToAction(nameof(TaxReports));
            }
        }

        private async Task<EMP201Data> GenerateEMP201Data()
        {
            var emp201Data = new EMP201Data
            {
                TaxPeriod = DateTime.UtcNow,
                GeneratedAt = DateTime.UtcNow
            };

            // Get FNF tax records by querying FnfCalculations and projecting to FnfTaxRecord
            var fnfCalculations = await _context.FnfCalculations
                .Include(fnf => fnf.Resignation)
                    .ThenInclude(r => r.Employee)
                .Where(fnf => (fnf.TaxDeducted ?? 0) > 0 &&
                             fnf.CalculationDate.Month == DateTime.UtcNow.Month &&
                             fnf.CalculationDate.Year == DateTime.UtcNow.Year)
                .ToListAsync();

            // Project FnfCalculation entities to FnfTaxRecord DTOs
            emp201Data.FnfTaxRecords = fnfCalculations.Select(fnf => new FnfTaxRecord
            {
                EmployeeName = fnf.Resignation?.Employee?.FullName ?? "Unknown",
                EmployeeTaxNumber = fnf.Resignation?.Employee?.SAIdNumber ?? "Unknown",
                TaxableAmount = (fnf.NoticePay ?? 0) + (fnf.LeaveEncashment ?? 0) +
                               (fnf.Gratuity ?? 0) + (fnf.OtherDues ?? 0) + fnf.BonusProrated,
                TaxDeducted = fnf.TaxDeducted ?? 0,
                PaymentDate = fnf.CalculationDate
            }).ToList();

            // Get reimbursement tax records
            var taxCalculations = await _context.TaxCalculations
                .Include(tc => tc.ExpenseItem)
                    .ThenInclude(ei => ei.ExpenseClaim)
                        .ThenInclude(ec => ec.Employee)
                .Include(tc => tc.ExpenseItem)
                    .ThenInclude(ei => ei.ClaimCategory)
                .Where(tc => tc.ExpenseItem.ExpenseClaim.PaymentMode == "Payroll" &&
                            tc.CreatedAt.Month == DateTime.UtcNow.Month &&
                            tc.CreatedAt.Year == DateTime.UtcNow.Year)
                .ToListAsync();

            emp201Data.ReimbursementTaxRecords = taxCalculations.Select(tc => new ReimbursementTaxRecord
            {
                EmployeeName = tc.ExpenseItem?.ExpenseClaim?.Employee?.FullName ?? "Unknown",
                Category = tc.ExpenseItem?.ClaimCategory?.Name ?? "Unknown",
                Amount = tc.ExpenseItem.Amount,        // Direct access, no null check needed
                VATAmount = tc.VATAmount,              // Direct access, no null check needed
                TaxableAmount = tc.TaxableAmount       // Direct access, no null check needed
            }).ToList();

            return emp201Data;
        }

        private async Task PopulateFinalSettlementViewData()
        {
            ViewBag.Resignations = new SelectList(
                await _context.EmployeeResignations
                    .Include(r => r.Employee)
                    .Where(r => r.ClearanceStatus != ClearanceStatus.Completed)
                    .Select(r => new { r.Id, Display = $"{r.Employee.FullName} - {r.ResignationDate:yyyy-MM-dd}" })
                    .ToListAsync(),
                "Id", "Display");

            ViewBag.BankDetails = new SelectList(
                await _context.EmployeeBankDetails
                    .Include(ebd => ebd.Employee)
                    .Where(ebd => ebd.IsActive)
                    .Select(ebd => new { ebd.Id, Display = $"{ebd.Employee.FullName} - {ebd.BankName} ({ebd.AccountNumber})" })
                    .ToListAsync(),
                "Id", "Display");
        }

        private async Task<DateTime?> GetLastExportDate()
        {
            return DateTime.UtcNow.AddDays(-1);
        }

        private async Task<Guid> GetEscalationTemplateId()
        {
            var template = await _context.ReminderTemplates
                .FirstOrDefaultAsync(rt => rt.Name == "ApprovalEscalation" && rt.IsActive);

            return template?.Id ?? Guid.NewGuid();
        }

        private Guid GetCurrentUserId()
        {
            return Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());
        }

        #endregion
    }

    #region View Models

    public class ReimbursementBatchViewModel
    {
        public List<ExpenseClaim> Reimbursements { get; set; } = new();
        public decimal TotalAmount { get; set; }
        public int TotalCount { get; set; }
        public DateTime BatchDate { get; set; }
    }

    public class PayrollExportsViewModel
    {
        public DateTime ExportDate { get; set; }
        public bool IncludePromotions { get; set; } = true;
        public bool IncludeTransfers { get; set; } = true;
        public bool IncludeLeaveBalances { get; set; } = true;
        public bool IncludeReimbursements { get; set; } = true;
    }

    public class PayrollExportRequest
    {
        [Required]
        public string ExportPeriod { get; set; } = $"{DateTime.Now:yyyy-MM}";

        [Required]
        public string ExportFormat { get; set; } = "JSON";

        public bool IncludePromotions { get; set; } = true;
        public bool IncludeTransfers { get; set; } = true;
        public bool IncludeLeaveBalances { get; set; } = true;
        public bool IncludeReimbursements { get; set; } = true;
    }

    public class PayrollExportData
    {
        public DateTime GeneratedAt { get; set; }
        public string Period { get; set; }
        public List<PromotionExport> Promotions { get; set; } = new();
        public List<TransferExport> Transfers { get; set; } = new();
        public List<LeaveBalanceExport> LeaveBalances { get; set; } = new();
    }

    public class PromotionExport
    {
        public string EmployeeNumber { get; set; }
        public DateTime EffectiveDate { get; set; }
        public string NewDesignation { get; set; }
        public string NewDepartment { get; set; }
        public decimal? SalaryChange { get; set; }
    }

    public class TransferExport
    {
        public string EmployeeNumber { get; set; }
        public DateTime EffectiveDate { get; set; }
        public string NewDepartment { get; set; }
        public string NewLocation { get; set; }
    }

    public class LeaveBalanceExport
    {
        public string EmployeeNumber { get; set; }
        public string LeaveType { get; set; }
        public decimal CurrentBalance { get; set; }
    }

    public class ExternalPayrollFeedsViewModel
    {
        public DateTime? LastExportDate { get; set; }
        public int EmployeeCount { get; set; }
        public int PendingPromotions { get; set; }
        public int PendingTransfers { get; set; }
        public int PendingReimbursements { get; set; }
    }

    public class TaxReportsViewModel
    {
        public DateTime TaxPeriod { get; set; }
        public List<FnfCalculation> FnfTaxRecords { get; set; } = new();
        public List<TaxCalculation> ReimbursementTaxRecords { get; set; } = new();
    }

    public class EMP201Data
    {
        public DateTime TaxPeriod { get; set; }
        public DateTime GeneratedAt { get; set; }
        public List<FnfTaxRecord> FnfTaxRecords { get; set; } = new();
        public List<ReimbursementTaxRecord> ReimbursementTaxRecords { get; set; } = new();
    }

    public class FnfTaxRecord
    {
        public string EmployeeName { get; set; }
        public string EmployeeTaxNumber { get; set; }
        public decimal TaxableAmount { get; set; }
        public decimal TaxDeducted { get; set; }
        public DateTime PaymentDate { get; set; }
    }

    public class ReimbursementTaxRecord
    {
        public string EmployeeName { get; set; }
        public string Category { get; set; }
        public decimal Amount { get; set; }
        public decimal VATAmount { get; set; }
        public decimal TaxableAmount { get; set; }
    }

    #endregion
}