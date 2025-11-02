using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Controllers.HRMS.Payroll;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.HRMS;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Sybil_MargretERP.Controllers.HRMS.Payroll_Tax_and_Reports
{
    public class PayrollTaxController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<PayrollTaxController> _logger;

        public PayrollTaxController(ApplicationDbContext context, ILogger<PayrollTaxController> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region 1. Exit Taxation Management

        // GET: PayrollTax/ExitTaxation
        public async Task<IActionResult> ExitTaxation()
        {
            var exitTaxData = await _context.FnfCalculations
                .Include(fnf => fnf.Resignation)
                    .ThenInclude(r => r.Employee)
                .Include(fnf => fnf.BankDetails)
                .Where(fnf => (fnf.TaxDeducted ?? 0) > 0)
                .OrderByDescending(fnf => fnf.CalculationDate)
                .ToListAsync();

            return View(exitTaxData);
        }

        // GET: PayrollTax/CreateExitTaxRecord
        public async Task<IActionResult> CreateExitTaxRecord()
        {
            await PopulateExitTaxViewData();
            return View();
        }

        // POST: PayrollTax/CreateExitTaxRecord
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateExitTaxRecord(ExitTaxationViewModel model)
        {
            if (ModelState.IsValid)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Create FNF Calculation
                    var fnfCalculation = new FnfCalculation
                    {
                        Id = Guid.NewGuid(),
                        ResignationId = model.ResignationId,
                        BankDetailsId = model.BankDetailsId,
                        CalculationDate = DateTime.UtcNow,
                        Status = "TaxPending",
                        CreatedBy = GetCurrentUserId(),
                        ModifiedBy = GetCurrentUserId()
                    };

                    // Calculate tax components
                    await CalculateExitTaxComponents(fnfCalculation, model);

                    _context.Add(fnfCalculation);

                    // Create accounting entries for tax
                    await CreateTaxAccountingEntries(fnfCalculation);

                    // Create supporting documents record
                    await CreateSupportingDocuments(fnfCalculation, model);

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["SuccessMessage"] = "Exit tax record created successfully!";
                    return RedirectToAction(nameof(ExitTaxDetails), new { id = fnfCalculation.Id });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error creating exit tax record");
                    ModelState.AddModelError("", "Error creating exit tax record. Please try again.");
                }
            }

            await PopulateExitTaxViewData();
            return View(model);
        }

        // GET: PayrollTax/ExitTaxDetails/5
        public async Task<IActionResult> ExitTaxDetails(Guid id)
        {
            var fnfCalculation = await _context.FnfCalculations
                .Include(fnf => fnf.Resignation)
                    .ThenInclude(r => r.Employee)
                .Include(fnf => fnf.BankDetails)
                .FirstOrDefaultAsync(fnf => fnf.Id == id);

            if (fnfCalculation == null)
            {
                return NotFound();
            }

            // Load related data
            var accountingEntries = await _context.AccountingEntries
                .Where(ae => ae.ReferenceEntity == "FnfCalculation" && ae.ReferenceId == id)
                .ToListAsync();

            var supportingDocuments = await _context.EmployeeDocuments
                .Include(ed => ed.DocumentType)
                .Where(ed => ed.EmployeeId == fnfCalculation.Resignation.EmployeeId &&
                            ed.Tags.Contains("ExitTax"))
                .ToListAsync();

            ViewBag.AccountingEntries = accountingEntries;
            ViewBag.SupportingDocuments = supportingDocuments;

            return View(fnfCalculation);
        }

        #endregion

        #region 2. VAT and Reimbursement Reporting

        // GET: PayrollTax/VATReporting
        public async Task<IActionResult> VATReporting()
        {
            var vatData = await _context.TaxCalculations
                .Include(tc => tc.ExpenseItem)
                    .ThenInclude(ei => ei.ExpenseClaim)
                        .ThenInclude(ec => ec.Employee)
                .Include(tc => tc.ExpenseItem)
                    .ThenInclude(ei => ei.ClaimCategory)
                .Where(tc => tc.VATRate > 0)
                .OrderByDescending(tc => tc.CreatedAt)
                .ToListAsync();

            return View(vatData);
        }

        // GET: PayrollTax/ReimbursementVAT
        public async Task<IActionResult> ReimbursementVAT()
        {
            var reimbursementVAT = await _context.ExpenseClaims
                .Include(ec => ec.Employee)
                .Include(ec => ec.Company)
                .Include(ec => ec.ExpenseItems)
                    .ThenInclude(ei => ei.TaxCalculations)
                .Include(ec => ec.ApprovalInstances)
                .Where(ec => ec.ExpenseItems.Any(ei => ei.TaxCalculations.Any(tc => tc.VATRate > 0)))
                .OrderByDescending(ec => ec.CreatedAt)
                .ToListAsync();

            return View(reimbursementVAT);
        }

        // POST: PayrollTax/GenerateVATReport
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateVATReport(VATReportRequest request)
        {
            try
            {
                var vatReport = await GenerateVATReportData(request);

                if (request.ExportFormat == "JSON")
                {
                    var jsonData = JsonSerializer.Serialize(vatReport, new JsonSerializerOptions { WriteIndented = true });
                    var fileName = $"vat-report-{request.StartDate:yyyyMMdd}-{request.EndDate:yyyyMMdd}.json";
                    return File(System.Text.Encoding.UTF8.GetBytes(jsonData), "application/json", fileName);
                }
                else // CSV
                {
                    var csvData = ConvertVATReportToCsv(vatReport);
                    var fileName = $"vat-report-{request.StartDate:yyyyMMdd}-{request.EndDate:yyyyMMdd}.csv";
                    return File(System.Text.Encoding.UTF8.GetBytes(csvData), "text/csv", fileName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating VAT report");
                TempData["ErrorMessage"] = "Error generating VAT report. Please try again.";
                return RedirectToAction(nameof(VATReporting));
            }
        }

        #endregion

        #region 3. Payroll Tax Exports and Submissions

        // GET: PayrollTax/TaxExports
        // GET: PayrollTax/TaxExports
        public async Task<IActionResult> TaxExports()
        {
            var exports = new TaxExportsViewModel
            {
                ExportDate = DateTime.UtcNow,
                LastEMP201Export = await GetLastEMP201ExportDate(),
                LastEMP501Export = await GetLastEMP501ExportDate(),
                LastVATExport = await GetLastVATExportDate(),
                EmployeesCount = await _context.Employees.CountAsync(e => e.Status == EmployeeStatus.Active),
                VATAmount = await _context.TaxCalculations
                    .Where(tc => tc.CreatedAt.Month == DateTime.UtcNow.Month)
                    .SumAsync(tc => tc.VATAmount),
                VATRecords = await _context.TaxCalculations
                    .Where(tc => tc.CreatedAt.Month == DateTime.UtcNow.Month)
                    .CountAsync()
            };

            return View(exports);
        }

        // POST: PayrollTax/GenerateEMP201
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateEMP201(EMP201GenerationRequest request)
        {
            try
            {
                var emp201Data = await GenerateEMP201Data(request);

                // Create payroll tax export record
                var exportRecord = new PayrollTaxExport
                {
                    Id = Guid.NewGuid(),
                    ExportType = "EMP201",
                    TaxPeriod = request.TaxPeriod,
                    GeneratedAt = DateTime.UtcNow,
                    Data = JsonSerializer.Serialize(emp201Data),
                    Status = "Generated",
                    CreatedBy = GetCurrentUserId(),
                    ModifiedBy = GetCurrentUserId()
                };

                _context.Add(exportRecord);
                await _context.SaveChangesAsync();

                if (request.ReportFormat == "JSON")
                {
                    var jsonData = JsonSerializer.Serialize(emp201Data, new JsonSerializerOptions { WriteIndented = true });
                    var fileName = $"EMP201-{request.TaxPeriod}.json";
                    return File(System.Text.Encoding.UTF8.GetBytes(jsonData), "application/json", fileName);
                }
                else // CSV
                {
                    var csvData = ConvertEMP201ToCsv(emp201Data);
                    var fileName = $"EMP201-{request.TaxPeriod}.csv";
                    return File(System.Text.Encoding.UTF8.GetBytes(csvData), "text/csv", fileName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating EMP201 report");
                TempData["ErrorMessage"] = "Error generating EMP201 report. Please try again.";
                return RedirectToAction(nameof(TaxExports));
            }
        }

        // POST: PayrollTax/GenerateEMP501
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateEMP501(EMP501GenerationRequest request)
        {
            try
            {
                var emp501Data = await GenerateEMP501Data(request);

                // Create payroll tax export record
                var exportRecord = new PayrollTaxExport
                {
                    Id = Guid.NewGuid(),
                    ExportType = "EMP501",
                    TaxPeriod = request.TaxPeriod,
                    GeneratedAt = DateTime.UtcNow,
                    Data = JsonSerializer.Serialize(emp501Data),
                    Status = "Generated",
                    CreatedBy = GetCurrentUserId(),
                    ModifiedBy = GetCurrentUserId()
                };

                _context.Add(exportRecord);
                await _context.SaveChangesAsync();

                if (request.ReportFormat == "JSON")
                {
                    var jsonData = JsonSerializer.Serialize(emp501Data, new JsonSerializerOptions { WriteIndented = true });
                    var fileName = $"EMP501-{request.TaxPeriod}.json";
                    return File(System.Text.Encoding.UTF8.GetBytes(jsonData), "application/json", fileName);
                }
                else // CSV
                {
                    var csvData = ConvertEMP501ToCsv(emp501Data);
                    var fileName = $"EMP501-{request.TaxPeriod}.csv";
                    return File(System.Text.Encoding.UTF8.GetBytes(csvData), "text/csv", fileName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating EMP501 report");
                TempData["ErrorMessage"] = "Error generating EMP501 report. Please try again.";
                return RedirectToAction(nameof(TaxExports));
            }
        }

        #endregion

        #region 4. Approval and Audit Trail Management

        // GET: PayrollTax/TaxApprovals
        public async Task<IActionResult> TaxApprovals()
        {
            var currentUserId = GetCurrentUserId();

            var taxApprovals = await _context.ApprovalInstances
                .Include(ai => ai.ApprovalLevel)
                .Include(ai => ai.Approver)
                .Include(ai => ai.Workflow)
                .Where(ai => ai.ApproverId == currentUserId &&
                             ai.status == Status.Pending &&
                             (ai.EntityType == "FnfCalculation" || ai.EntityType == "TaxCalculation"))
                .OrderBy(ai => ai.CreatedAt)
                .ToListAsync();

            return View(taxApprovals);
        }

        // GET: PayrollTax/AuditTrail
        public async Task<IActionResult> AuditTrail()
        {
            var auditData = new AuditTrailViewModel
            {
                TaxApprovals = await _context.ApprovalInstances
                    .Include(ai => ai.Approver)
                    .Include(ai => ai.Workflow)
                    .Where(ai => ai.EntityType == "FnfCalculation" || ai.EntityType == "TaxCalculation")
                    .OrderByDescending(ai => ai.CreatedAt)
                    .Take(100)
                    .ToListAsync(),

                NotificationLogs = await _context.NotificationDeliveryLogs
                    .Include(ndl => ndl.Reminder)
                    .Where(ndl => ndl.Reminder.Template.Name.Contains("Tax") ||
                                 ndl.Reminder.Template.Name.Contains("Approval"))
                    .OrderByDescending(ndl => ndl.SentAt)
                    .Take(50)
                    .ToListAsync(),

                ExportHistory = await _context.PayrollTaxExports
                    .OrderByDescending(pte => pte.GeneratedAt)
                    .Take(20)
                    .ToListAsync()
            };

            return View(auditData);
        }

        // POST: PayrollTax/ApproveTaxTransaction
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveTaxTransaction(Guid approvalInstanceId)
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
                approvalInstance.ModifiedBy = GetCurrentUserId();
                approvalInstance.ModifiedAt = DateTime.UtcNow;

                // Update entity status based on approval
                if (approvalInstance.EntityType == "FnfCalculation")
                {
                    var fnfCalculation = await _context.FnfCalculations
                        .FirstOrDefaultAsync(fnf => fnf.Id == approvalInstance.EntityId);
                    if (fnfCalculation != null)
                    {
                        fnfCalculation.Status = "TaxApproved";
                        fnfCalculation.ModifiedBy = GetCurrentUserId();
                        fnfCalculation.ModifiedAt = DateTime.UtcNow;
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Tax transaction approved successfully!";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error approving tax transaction");
                TempData["ErrorMessage"] = "Error approving tax transaction. Please try again.";
            }

            return RedirectToAction(nameof(TaxApprovals));
        }

        #endregion

        #region 5. Supporting Documents and Evidence

        // GET: PayrollTax/SupportingEvidence
        public async Task<IActionResult> SupportingEvidence(string entityType, Guid entityId)
        {
            List<EmployeeDocument> documents = new();
            object entity = null;

            if (entityType == "FnfCalculation")
            {
                entity = await _context.FnfCalculations
                    .Include(fnf => fnf.Resignation)
                        .ThenInclude(r => r.Employee)
                    .FirstOrDefaultAsync(fnf => fnf.Id == entityId);

                if (entity != null)
                {
                    var fnf = entity as FnfCalculation;
                    documents = await _context.EmployeeDocuments
                        .Include(ed => ed.DocumentType)
                        .Where(ed => ed.EmployeeId == fnf.Resignation.EmployeeId &&
                                    ed.Tags.Contains("TaxEvidence"))
                        .ToListAsync();
                }
            }
            else if (entityType == "ExpenseClaim")
            {
                entity = await _context.ExpenseClaims
                    .Include(ec => ec.Employee)
                    .Include(ec => ec.ExpenseItems)
                        .ThenInclude(ei => ei.Document)
                    .FirstOrDefaultAsync(ec => ec.Id == entityId);

                if (entity != null)
                {
                    var claim = entity as ExpenseClaim;
                    documents = claim.ExpenseItems
                        .Where(ei => ei.Document != null)
                        .Select(ei => ei.Document)
                        .ToList();
                }
            }

            ViewBag.EntityType = entityType;
            ViewBag.EntityId = entityId;
            ViewBag.Entity = entity;
            return View(documents);
        }

        // POST: PayrollTax/UploadSupportingDocument
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadSupportingDocument(SupportingDocumentUpload model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var document = new EmployeeDocument
                    {
                        Id = Guid.NewGuid(),
                        EmployeeId = model.EmployeeId,
                        DocumentTypeId = model.DocumentTypeId,
                        FileName = model.File.FileName,
                        FileSize = model.File.Length,
                        UploadedBy = GetCurrentUserId(),
                        UploadedAt = DateTime.UtcNow,
                        Tags = "TaxEvidence",
                        IsVerified = false
                    };

                    // In a real application, you would save the file to storage
                    // and store the path in document.FilePath

                    _context.Add(document);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Supporting document uploaded successfully!";
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error uploading supporting document");
                    TempData["ErrorMessage"] = "Error uploading supporting document. Please try again.";
                }
            }

            return RedirectToAction(nameof(SupportingEvidence), new { entityType = model.EntityType, entityId = model.EntityId });
        }

        #endregion

        #region Helper Methods

        private async Task CalculateExitTaxComponents(FnfCalculation fnfCalculation, ExitTaxationViewModel model)
        {
            var resignation = await _context.EmployeeResignations
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.Id == model.ResignationId);

            if (resignation == null) return;

            // Calculate tax components (simplified)
            fnfCalculation.NoticePay = model.NoticePay;
            fnfCalculation.LeaveEncashment = model.LeaveEncashment;
            fnfCalculation.Gratuity = model.Gratuity;
            fnfCalculation.OtherDues = model.OtherDues;
            fnfCalculation.BonusProrated = model.BonusProrated;

            // Calculate tax (simplified calculation)
            var taxableAmount = (model.NoticePay ?? 0) + (model.LeaveEncashment ?? 0) +
                               (model.Gratuity ?? 0) + (model.OtherDues ?? 0) + model.BonusProrated;

            fnfCalculation.TaxDeducted = CalculateTaxAmount(taxableAmount, resignation.Employee);

            // Calculate net payable
            var totalDeductions = fnfCalculation.LoanRecovery + fnfCalculation.OtherDeductions +
                                 (fnfCalculation.TaxDeducted ?? 0);

            fnfCalculation.NetPayable = taxableAmount - totalDeductions;

            // Store calculation details
            fnfCalculation.CalculationDetails = JsonSerializer.Serialize(new
            {
                CalculationDate = DateTime.UtcNow,
                TaxableAmount = taxableAmount,
                TaxRate = "18%", // Simplified
                TaxCalculated = fnfCalculation.TaxDeducted
            });
        }

        private decimal? CalculateTaxAmount(decimal taxableAmount, Employee employee)
        {
            // Simplified tax calculation - in practice, use SARS tax tables
            // This should be replaced with proper tax calculation logic
            return taxableAmount * 0.18m;
        }

        private async Task CreateTaxAccountingEntries(FnfCalculation fnfCalculation)
        {
            if (fnfCalculation.TaxDeducted.HasValue && fnfCalculation.TaxDeducted > 0)
            {
                var taxEntry = new AccountingEntry
                {
                    Id = Guid.NewGuid(),
                    ReferenceEntity = "FnfCalculation",
                    ReferenceId = fnfCalculation.Id,
                    EntryDate = DateTime.UtcNow,
                    Amount = fnfCalculation.TaxDeducted.Value,
                    Currency = "ZAR",
                    Description = $"PAYE Tax - Final Settlement",
                    Status = "Posted",
                    CreatedBy = GetCurrentUserId(),
                    ModifiedBy = GetCurrentUserId()
                };

                _context.AccountingEntries.Add(taxEntry);
            }
        }

        private async Task CreateSupportingDocuments(FnfCalculation fnfCalculation, ExitTaxationViewModel model)
        {
            // This would typically handle file uploads and document creation
            // For now, we'll just log the action
            _logger.LogInformation("Supporting documents created for FNF calculation {FnfId}", fnfCalculation.Id);
        }

        private async Task<VATReportData> GenerateVATReportData(VATReportRequest request)
        {
            var vatData = await _context.TaxCalculations
                .Include(tc => tc.ExpenseItem)
                    .ThenInclude(ei => ei.ExpenseClaim)
                        .ThenInclude(ec => ec.Employee)
                .Include(tc => tc.ExpenseItem)
                    .ThenInclude(ei => ei.ClaimCategory)
                .Where(tc => tc.VATRate > 0 &&
                            tc.CreatedAt >= request.StartDate &&
                            tc.CreatedAt <= request.EndDate)
                .ToListAsync();

            var report = new VATReportData
            {
                Period = $"{request.StartDate:yyyy-MM-dd} to {request.EndDate:yyyy-MM-dd}",
                GeneratedAt = DateTime.UtcNow,
                TotalVATAmount = vatData.Sum(tc => tc.VATAmount), // Direct sum, no null check needed
                TotalTaxableAmount = vatData.Sum(tc => tc.TaxableAmount),
                Records = vatData.Select(tc => new VATRecord
                {
                    EmployeeName = tc.ExpenseItem.ExpenseClaim.Employee.FullName,
                    Category = tc.ExpenseItem.ClaimCategory.Name,
                    Amount = tc.ExpenseItem.Amount,
                    VATRate = tc.VATRate, // Direct assignment, no null check needed
                    VATAmount = tc.VATAmount, // Direct assignment, no null check needed
                    TaxableAmount = tc.TaxableAmount,
                    TransactionDate = tc.CreatedAt
                }).ToList()
            };

            return report;
        }

        private async Task<EMP201Data> GenerateEMP201Data(EMP201GenerationRequest request)
        {
            var emp201Data = new EMP201Data
            {
                TaxPeriod = request.TaxPeriod,
                GeneratedAt = DateTime.UtcNow
            };

            // Get FNF tax records
            var fnfCalculations = await _context.FnfCalculations
                .Include(fnf => fnf.Resignation)
                    .ThenInclude(r => r.Employee)
                .Where(fnf => (fnf.TaxDeducted ?? 0) > 0)
                .ToListAsync();

            emp201Data.FnfTaxRecords = fnfCalculations.Select(fnf => new FnfTaxRecord
            {
                EmployeeName = fnf.Resignation.Employee.FullName,
                EmployeeTaxNumber = fnf.Resignation.Employee.SAIdNumber,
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
                .Where(tc => tc.ExpenseItem.ExpenseClaim.PaymentMode == "Payroll")
                .ToListAsync();

            emp201Data.ReimbursementTaxRecords = taxCalculations.Select(tc => new ReimbursementTaxRecord
            {
                EmployeeName = tc.ExpenseItem.ExpenseClaim.Employee.FullName,
                Category = tc.ExpenseItem.ClaimCategory.Name,
                Amount = tc.ExpenseItem.Amount,
                VATAmount = tc.VATAmount, // Direct assignment, no null check needed
                TaxableAmount = tc.TaxableAmount
            }).ToList();
            return emp201Data;
        }

        private async Task<EMP501Data> GenerateEMP501Data(EMP501GenerationRequest request)
        {
            // EMP501 would include year-to-date data for IRP5 certificates
            // This is a simplified version
            var emp501Data = new EMP501Data
            {
                TaxYear = request.TaxPeriod.Substring(0, 4),
                GeneratedAt = DateTime.UtcNow
            };

            // Implementation would gather year-to-date tax data
            // This is a placeholder implementation

            return emp501Data;
        }

        private string ConvertVATReportToCsv(VATReportData vatReport)
        {
            var csvLines = new List<string>
            {
                "VAT Report",
                $"Period: {vatReport.Period}",
                $"Generated: {vatReport.GeneratedAt:yyyy-MM-dd HH:mm:ss}",
                ""
            };

            csvLines.Add("EmployeeName,Category,Amount,VATRate,VATAmount,TaxableAmount,TransactionDate");
            foreach (var record in vatReport.Records)
            {
                csvLines.Add($"{record.EmployeeName},{record.Category},{record.Amount},{record.VATRate},{record.VATAmount},{record.TaxableAmount},{record.TransactionDate:yyyy-MM-dd}");
            }

            csvLines.Add("");
            csvLines.Add($"Total VAT Amount,{vatReport.TotalVATAmount}");
            csvLines.Add($"Total Taxable Amount,{vatReport.TotalTaxableAmount}");

            return string.Join(Environment.NewLine, csvLines);
        }

        private string ConvertEMP201ToCsv(EMP201Data emp201Data)
        {
            var csvLines = new List<string>
            {
                "EMP201 Report",
                $"Tax Period: {emp201Data.TaxPeriod}",
                $"Generated: {emp201Data.GeneratedAt:yyyy-MM-dd HH:mm:ss}",
                ""
            };

            // Add FNF records
            csvLines.Add("FNF Tax Records");
            csvLines.Add("EmployeeName,EmployeeTaxNumber,TaxableAmount,TaxDeducted,PaymentDate");
            foreach (var record in emp201Data.FnfTaxRecords)
            {
                csvLines.Add($"{record.EmployeeName},{record.EmployeeTaxNumber},{record.TaxableAmount},{record.TaxDeducted},{record.PaymentDate:yyyy-MM-dd}");
            }

            csvLines.Add("");
            csvLines.Add("Reimbursement Tax Records");
            csvLines.Add("EmployeeName,Category,Amount,VATAmount,TaxableAmount");
            foreach (var record in emp201Data.ReimbursementTaxRecords)
            {
                csvLines.Add($"{record.EmployeeName},{record.Category},{record.Amount},{record.VATAmount},{record.TaxableAmount}");
            }

            return string.Join(Environment.NewLine, csvLines);
        }

        private string ConvertEMP501ToCsv(EMP501Data emp501Data)
        {
            // Implementation for EMP501 CSV conversion
            return "EMP501 CSV data would be generated here";
        }

        private async Task PopulateExitTaxViewData()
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

        private async Task<DateTime?> GetLastEMP201ExportDate()
        {
            var lastExport = await _context.PayrollTaxExports
                .Where(pte => pte.ExportType == "EMP201")
                .OrderByDescending(pte => pte.GeneratedAt)
                .FirstOrDefaultAsync();

            return lastExport?.GeneratedAt;
        }

        private async Task<DateTime?> GetLastEMP501ExportDate()
        {
            var lastExport = await _context.PayrollTaxExports
                .Where(pte => pte.ExportType == "EMP501")
                .OrderByDescending(pte => pte.GeneratedAt)
                .FirstOrDefaultAsync();

            return lastExport?.GeneratedAt;
        }

        private async Task<DateTime?> GetLastVATExportDate()
        {
            var lastExport = await _context.PayrollTaxExports
                .Where(pte => pte.ExportType == "VAT")
                .OrderByDescending(pte => pte.GeneratedAt)
                .FirstOrDefaultAsync();

            return lastExport?.GeneratedAt;
        }

        private Guid GetCurrentUserId()
        {
            return Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());
        }

        #endregion
    }

    #region View Models

    public class ExitTaxationViewModel
    {
        [Required]
        public Guid ResignationId { get; set; }

        [Required]
        public Guid BankDetailsId { get; set; }

        [Display(Name = "Notice Pay")]
        public decimal? NoticePay { get; set; }

        [Display(Name = "Leave Encashment")]
        public decimal? LeaveEncashment { get; set; }

        [Display(Name = "Gratuity")]
        public decimal? Gratuity { get; set; }

        [Display(Name = "Other Dues")]
        public decimal? OtherDues { get; set; }

        [Display(Name = "Prorated Bonus")]
        public decimal BonusProrated { get; set; }
    }

    public class VATReportRequest
    {
        [Required]
        [Display(Name = "Start Date")]
        public DateTime StartDate { get; set; } = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);

        [Required]
        [Display(Name = "End Date")]
        public DateTime EndDate { get; set; } = DateTime.Now;

        [Required]
        [Display(Name = "Export Format")]
        public string ExportFormat { get; set; } = "JSON";
    }

    public class VATReportData
    {
        public string Period { get; set; }
        public DateTime GeneratedAt { get; set; }
        public decimal TotalVATAmount { get; set; }
        public decimal TotalTaxableAmount { get; set; }
        public List<VATRecord> Records { get; set; } = new();
    }

    public class VATRecord
    {
        public string EmployeeName { get; set; }
        public string Category { get; set; }
        public decimal Amount { get; set; }
        public decimal VATRate { get; set; }
        public decimal VATAmount { get; set; }
        public decimal TaxableAmount { get; set; }
        public DateTime TransactionDate { get; set; }
    }

    public class TaxExportsViewModel
    {
        public DateTime ExportDate { get; set; }
        public DateTime? LastEMP201Export { get; set; }
        public DateTime? LastEMP501Export { get; set; }
        public DateTime? LastVATExport { get; set; }
        public int EmployeesCount { get; set; }
        public decimal VATAmount { get; set; }
        public int VATRecords { get; set; }
    }

    public class EMP201GenerationRequest
    {
        [Required]
        [Display(Name = "Tax Period")]
        public string TaxPeriod { get; set; } = $"{DateTime.Now:yyyy-MM}";

        [Required]
        [Display(Name = "Report Format")]
        public string ReportFormat { get; set; } = "JSON";
    }

    public class EMP501GenerationRequest
    {
        [Required]
        [Display(Name = "Tax Period")]
        public string TaxPeriod { get; set; } = $"{DateTime.Now:yyyy-MM}";

        [Required]
        [Display(Name = "Report Format")]
        public string ReportFormat { get; set; } = "JSON";
    }

    public class EMP201Data
    {
        public string TaxPeriod { get; set; }
        public DateTime GeneratedAt { get; set; }
        public List<FnfTaxRecord> FnfTaxRecords { get; set; } = new();
        public List<ReimbursementTaxRecord> ReimbursementTaxRecords { get; set; } = new();
    }

    public class EMP501Data
    {
        public string TaxYear { get; set; }
        public DateTime GeneratedAt { get; set; }
        // Additional EMP501 specific properties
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

    public class AuditTrailViewModel
    {
        public List<ApprovalInstance> TaxApprovals { get; set; } = new();
        public List<NotificationDeliveryLog> NotificationLogs { get; set; } = new();
        public List<PayrollTaxExport> ExportHistory { get; set; } = new();
    }

    public class SupportingDocumentUpload
    {
        [Required]
        public Guid EmployeeId { get; set; }

        [Required]
        public string EntityType { get; set; }

        [Required]
        public Guid EntityId { get; set; }

        [Required]
        public Guid DocumentTypeId { get; set; }

        [Required]
        public IFormFile File { get; set; }
    }

    // Entity for storing payroll tax exports
  

    #endregion
}
