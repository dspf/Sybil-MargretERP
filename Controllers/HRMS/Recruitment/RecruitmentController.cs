using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models;
using Sybil_MargretERP.Models.ATS.Candidate_Pipeline;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Sybil_MargretERP.Controllers.HRMS.Recruitment
{
    public class RecruitmentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<RecruitmentController> _logger;

        public RecruitmentController(ApplicationDbContext context, ILogger<RecruitmentController> logger)
        {
            _context = context;
            _logger = logger;
        }

        //#region 1. Job Offer Management

        //// GET: Recruitment/JobOffers
        //public async Task<IActionResult> JobOffers()
        //{
        //    var jobOffers = await _context.JobOffers
        //        .Include(jo => jo.JobApplicant)
        //            .ThenInclude(ja => ja.JobOpening)
        //                .ThenInclude(jo => jo.JobRequisition)
        //        .Include(jo => jo.EmployeeConversion)
        //        .Include(jo => jo.OfferApprovals)
        //        .Include(jo => jo.OfferDistributions)
        //        .Include(jo => jo.OfferResponses)
        //        .Include(jo => jo.OfferComplianceUpdates)
        //        .OrderByDescending(jo => jo.CreatedAt)
        //        .ToListAsync();

        //    return View(jobOffers);
        //}

        //// GET: Recruitment/CreateJobOffer
        //public async Task<IActionResult> CreateJobOffer()
        //{
        //    await PopulateJobOfferViewData();
        //    return View();
        //}

        //// POST: Recruitment/CreateJobOffer
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> CreateJobOffer(JobOfferViewModel model)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        using var transaction = await _context.Database.BeginTransactionAsync();
        //        try
        //        {
        //            var jobOffer = new JobOffer
        //            {
        //                Id = int(Id),
        //                JobApplicantId = model.JobApplicantId,
        //                OfferStatus = OfferStatus.Draft,
        //                OfferDetails = JsonSerializer.Serialize(new
        //                {
        //                    model.Designation,
        //                    model.Department,
        //                    model.Location,
        //                    model.CompensationAmount,
        //                    model.CompensationCurrency,
        //                    model.StartDate,
        //                    model.ReportingManager,
        //                    model.OfferTerms
        //                }),
        //                CreatedBy = GetCurrentUserId(),
        //                ModifiedBy = GetCurrentUserId()
        //            };

        //            _context.Add(jobOffer);

        //            // Create initial offer approval workflow
        //            await CreateOfferApprovalWorkflow(jobOffer);

        //            await _context.SaveChangesAsync();
        //            await transaction.CommitAsync();

        //            TempData["SuccessMessage"] = "Job offer created successfully!";
        //            return RedirectToAction(nameof(JobOfferDetails), new { id = jobOffer.Id });
        //        }
        //        catch (Exception ex)
        //        {
        //            await transaction.RollbackAsync();
        //            _logger.LogError(ex, "Error creating job offer");
        //            ModelState.AddModelError("", "Error creating job offer. Please try again.");
        //        }
        //    }

        //    await PopulateJobOfferViewData();
        //    return View(model);
        //}

        //// GET: Recruitment/JobOfferDetails/5
        //public async Task<IActionResult> JobOfferDetails(Guid id)
        //{
        //    var jobOffer = await _context.JobOffers
        //        .Include(jo => jo.JobApplicant)
        //            .ThenInclude(ja => ja.JobOpening)
        //                .ThenInclude(jo => jo.JobRequisition)
        //        .Include(jo => jo.EmployeeConversion)
        //        .Include(jo => jo.OfferApprovals)
        //        .Include(jo => jo.OfferDistributions)
        //        .Include(jo => jo.OfferResponses)
        //        .Include(jo => jo.OfferComplianceUpdates)
        //        .FirstOrDefaultAsync(jo => jo.Id == id);

        //    if (jobOffer == null)
        //    {
        //        return NotFound();
        //    }

        //    return View(jobOffer);
        //}

        //// POST: Recruitment/ExtendOffer
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> ExtendOffer(Guid id)
        //{
        //    var jobOffer = await _context.JobOffers.FindAsync(id);
        //    if (jobOffer == null)
        //    {
        //        return NotFound();
        //    }

        //    using var transaction = await _context.Database.BeginTransactionAsync();
        //    try
        //    {
        //        jobOffer.OfferStatus = OfferStatus.Extended;
        //        jobOffer.OfferExtendedDate = DateTime.UtcNow;
        //        jobOffer.ModifiedBy = GetCurrentUserId();
        //        jobOffer.ModifiedAt = DateTime.UtcNow;

        //        // Create offer distribution record
        //        var distribution = new OfferDistribution
        //        {
        //            Id = Guid.NewGuid(),
        //            JobOfferId = jobOffer.Id,
        //            DistributedTo = "Candidate",
        //            DistributionMethod = "Email",
        //            DistributedAt = DateTime.UtcNow,
        //            CreatedBy = GetCurrentUserId()
        //        };

        //        _context.Add(distribution);

        //        await _context.SaveChangesAsync();
        //        await transaction.CommitAsync();

        //        TempData["SuccessMessage"] = "Offer extended successfully!";
        //    }
        //    catch (Exception ex)
        //    {
        //        await transaction.RollbackAsync();
        //        _logger.LogError(ex, "Error extending offer");
        //        TempData["ErrorMessage"] = "Error extending offer. Please try again.";
        //    }

        //    return RedirectToAction(nameof(JobOfferDetails), new { id });
        //}

        //#endregion

        //#region 2. Offer Readiness and Compliance

        //// GET: Recruitment/OfferReadiness
        //public async Task<IActionResult> OfferReadiness()
        //{
        //    var readinessData = await _context.OfferReadinessAudits
        //        .Include(ora => ora.JobApplicant)
        //            .ThenInclude(ja => ja.JobOpening)
        //        .Include(ora => ora.JobApplicant)
        //            .ThenInclude(ja => ja.CompensationValidationResults)
        //        .Include(ora => ora.JobApplicant)
        //            .ThenInclude(ja => ja.CompensationEscalations)
        //        .OrderByDescending(ora => ora.AuditDate)
        //        .ToListAsync();

        //    return View(readinessData);
        //}

        //// GET: Recruitment/CompensationValidation
        //public async Task<IActionResult> CompensationValidation()
        //{
        //    var validationResults = await _context.CompensationValidationResults
        //        .Include(cvr => cvr.JobApplicant)
        //            .ThenInclude(ja => ja.JobOpening)
        //                .ThenInclude(jo => jo.JobRequisition)
        //        .Where(cvr => cvr.ValidationStatus == ValidationStatus.Pending)
        //        .OrderBy(cvr => cvr.ValidatedAt)
        //        .ToListAsync();

        //    return View(validationResults);
        //}

        //// POST: Recruitment/ValidateCompensation
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> ValidateCompensation(Guid validationResultId, ValidationStatus status, string comments)
        //{
        //    var validationResult = await _context.CompensationValidationResults
        //        .Include(cvr => cvr.JobApplicant)
        //        .FirstOrDefaultAsync(cvr => cvr.Id == validationResultId);

        //    if (validationResult == null)
        //    {
        //        return NotFound();
        //    }

        //    using var transaction = await _context.Database.BeginTransactionAsync();
        //    try
        //    {
        //        validationResult.ValidationStatus = status;
        //        validationResult.Comments = comments;
        //        validationResult.ValidatedAt = DateTime.UtcNow;
        //        validationResult.ModifiedBy = GetCurrentUserId();

        //        // Create audit record
        //        var audit = new OfferReadinessAudit
        //        {
        //            Id = Guid.NewGuid(),
        //            JobApplicantId = validationResult.JobApplicantId,
        //            AuditDate = DateTime.UtcNow,
        //            AuditType = "CompensationValidation",
        //            Status = status.ToString(),
        //            Findings = $"Compensation validation {status}: {comments}",
        //            CreatedBy = GetCurrentUserId()
        //        };

        //        _context.Add(audit);

        //        await _context.SaveChangesAsync();
        //        await transaction.CommitAsync();

        //        TempData["SuccessMessage"] = $"Compensation validation {status} successfully!";
        //    }
        //    catch (Exception ex)
        //    {
        //        await transaction.RollbackAsync();
        //        _logger.LogError(ex, "Error validating compensation");
        //        TempData["ErrorMessage"] = "Error validating compensation. Please try again.";
        //    }

        //    return RedirectToAction(nameof(CompensationValidation));
        //}

        //#endregion

        //#region 3. Offer Approval Workflow

        //// GET: Recruitment/OfferApprovals
        //public async Task<IActionResult> OfferApprovals()
        //{
        //    var currentUserId = GetCurrentUserId();

        //    var offerApprovals = await _context.OfferApprovals
        //        .Include(oa => oa.JobOffer)
        //            .ThenInclude(jo => jo.JobApplicant)
        //                .ThenInclude(ja => ja.JobOpening)
        //        .Where(oa => oa.ApproverId == currentUserId && oa.ApprovalStatus == ApprovalStatus.Pending)
        //        .OrderBy(oa => oa.CreatedAt)
        //        .ToListAsync();

        //    return View(offerApprovals);
        //}

        //// POST: Recruitment/ApproveOffer
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> ApproveOffer(Guid offerApprovalId, string comments)
        //{
        //    var offerApproval = await _context.OfferApprovals
        //        .Include(oa => oa.JobOffer)
        //        .FirstOrDefaultAsync(oa => oa.Id == offerApprovalId);

        //    if (offerApproval == null)
        //    {
        //        return NotFound();
        //    }

        //    using var transaction = await _context.Database.BeginTransactionAsync();
        //    try
        //    {
        //        offerApproval.ApprovalStatus = ApprovalStatus.Approved;
        //        offerApproval.ApprovalDate = DateTime.UtcNow;
        //        offerApproval.Comments = comments;
        //        offerApproval.ModifiedBy = GetCurrentUserId();

        //        // Check if all approvals are complete
        //        var pendingApprovals = await _context.OfferApprovals
        //            .Where(oa => oa.JobOfferId == offerApproval.JobOfferId && oa.ApprovalStatus == ApprovalStatus.Pending)
        //            .CountAsync();

        //        if (pendingApprovals == 0)
        //        {
        //            offerApproval.JobOffer.OfferStatus = OfferStatus.Approved;
        //            offerApproval.JobOffer.ModifiedBy = GetCurrentUserId();
        //            offerApproval.JobOffer.ModifiedAt = DateTime.UtcNow;
        //        }

        //        await _context.SaveChangesAsync();
        //        await transaction.CommitAsync();

        //        TempData["SuccessMessage"] = "Offer approved successfully!";
        //    }
        //    catch (Exception ex)
        //    {
        //        await transaction.RollbackAsync();
        //        _logger.LogError(ex, "Error approving offer");
        //        TempData["ErrorMessage"] = "Error approving offer. Please try again.";
        //    }

        //    return RedirectToAction(nameof(OfferApprovals));
        //}

        //#endregion

        //#region 4. Onboarding Initiation

        //// GET: Recruitment/InitiateOnboarding
        //public async Task<IActionResult> InitiateOnboarding(Guid jobOfferId)
        //{
        //    var jobOffer = await _context.JobOffers
        //        .Include(jo => jo.JobApplicant)
        //        .Include(jo => jo.EmployeeConversion)
        //        .FirstOrDefaultAsync(jo => jo.Id == jobOfferId);

        //    if (jobOffer == null)
        //    {
        //        return NotFound();
        //    }

        //    var model = new OnboardingInitiationViewModel
        //    {
        //        JobOfferId = jobOfferId,
        //        ApplicantName = jobOffer.JobApplicant.FullName,
        //        ProposedStartDate = DateTime.UtcNow.AddDays(14)
        //    };

        //    await PopulateOnboardingViewData();
        //    return View(model);
        //}

        //// POST: Recruitment/InitiateOnboarding
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> InitiateOnboarding(OnboardingInitiationViewModel model)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        using var transaction = await _context.Database.BeginTransactionAsync();
        //        try
        //        {
        //            var jobOffer = await _context.JobOffers
        //                .Include(jo => jo.JobApplicant)
        //                .FirstOrDefaultAsync(jo => jo.Id == model.JobOfferId);

        //            if (jobOffer == null)
        //            {
        //                return NotFound();
        //            }

        //            // Create employee record
        //            var employee = new Employee
        //            {
        //                Id = Guid.NewGuid(),
        //                EmployeeNumber = await GenerateEmployeeNumber(),
        //                FirstName = jobOffer.JobApplicant.FirstName,
        //                LastName = jobOffer.JobApplicant.LastName,
        //                WorkEmail = jobOffer.JobApplicant.Email,
        //                CompanyId = model.CompanyId,
        //                CurrentDepartmentId = model.DepartmentId,
        //                CurrentDesignationId = model.DesignationId,
        //                DateOfJoining = model.ProposedStartDate,
        //                Status = EmployeeStatus.Onboarding,
        //                CreatedBy = GetCurrentUserId(),
        //                ModifiedBy = GetCurrentUserId()
        //            };

        //            _context.Add(employee);

        //            // Create employee onboarding record
        //            var employeeOnboarding = new EmployeeOnboarding
        //            {
        //                Id = Guid.NewGuid(),
        //                EmployeeId = employee.Id,
        //                TemplateId = model.OnboardingTemplateId,
        //                StartDate = model.ProposedStartDate,
        //                Status = "InProgress",
        //                CreatedBy = GetCurrentUserId(),
        //                ModifiedBy = GetCurrentUserId()
        //            };

        //            _context.Add(employeeOnboarding);

        //            // Update job offer status
        //            jobOffer.OfferStatus = OfferStatus.Accepted;
        //            jobOffer.ModifiedBy = GetCurrentUserId();
        //            jobOffer.ModifiedAt = DateTime.UtcNow;

        //            // Create employee conversion record
        //            var conversion = new EmployeeConversion
        //            {
        //                Id = Guid.NewGuid(),
        //                JobOfferId = jobOffer.Id,
        //                EmployeeId = employee.Id,
        //                ConversionDate = DateTime.UtcNow,
        //                Status = "Converted",
        //                CreatedBy = GetCurrentUserId()
        //            };

        //            _context.Add(conversion);

        //            await _context.SaveChangesAsync();
        //            await transaction.CommitAsync();

        //            TempData["SuccessMessage"] = "Onboarding initiated successfully!";
        //            return RedirectToAction(nameof(OnboardingStatus), new { id = employeeOnboarding.Id });
        //        }
        //        catch (Exception ex)
        //        {
        //            await transaction.RollbackAsync();
        //            _logger.LogError(ex, "Error initiating onboarding");
        //            ModelState.AddModelError("", "Error initiating onboarding. Please try again.");
        //        }
        //    }

        //    await PopulateOnboardingViewData();
        //    return View(model);
        //}

        //// GET: Recruitment/OnboardingStatus/5
        //public async Task<IActionResult> OnboardingStatus(Guid id)
        //{
        //    var employeeOnboarding = await _context.EmployeeOnboardings
        //        .Include(eo => eo.Employee)
        //        .Include(eo => eo.Template)
        //            .ThenInclude(ot => ot.OnboardingTasks)
        //        .Include(eo => eo.TaskStatuses)
        //            .ThenInclude(ots => ots.Task)
        //        .Include(eo => eo.TaskStatuses)
        //            .ThenInclude(ots => ots.AssignedToEmployee)
        //        .FirstOrDefaultAsync(eo => eo.Id == id);

        //    if (employeeOnboarding == null)
        //    {
        //        return NotFound();
        //    }

        //    return View(employeeOnboarding);
        //}

        //#endregion

        //#region 5. Recruitment Analytics and Reporting

        //// GET: Recruitment/Analytics
        //public async Task<IActionResult> Analytics()
        //{
        //    var analytics = new RecruitmentAnalyticsViewModel
        //    {
        //        TotalOffers = await _context.JobOffers.CountAsync(),
        //        PendingOffers = await _context.JobOffers.CountAsync(jo => jo.OfferStatus == OfferStatus.Draft || jo.OfferStatus == OfferStatus.Extended),
        //        AcceptedOffers = await _context.JobOffers.CountAsync(jo => jo.OfferStatus == OfferStatus.Accepted),
        //        RejectedOffers = await _context.JobOffers.CountAsync(jo => jo.OfferStatus == OfferStatus.Declined),
        //        ActiveOnboardings = await _context.EmployeeOnboardings.CountAsync(eo => eo.Status == "InProgress"),
        //        CompletedOnboardings = await _context.EmployeeOnboardings.CountAsync(eo => eo.Status == "Completed")
        //    };

        //    // Time to fill metrics
        //    var recentOffers = await _context.JobOffers
        //        .Where(jo => jo.OfferStatus == OfferStatus.Accepted && jo.CreatedAt >= DateTime.UtcNow.AddMonths(-3))
        //        .ToListAsync();

        //    analytics.AverageTimeToFill = recentOffers.Any() ?
        //        recentOffers.Average(jo => (jo.ModifiedAt - jo.CreatedAt).TotalDays) : 0;

        //    return View(analytics);
        //}

        //// POST: Recruitment/GenerateOfferReport
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> GenerateOfferReport(OfferReportRequest request)
        //{
        //    try
        //    {
        //        var reportData = await GenerateOfferReportData(request);

        //        if (request.ExportFormat == "JSON")
        //        {
        //            var jsonData = JsonSerializer.Serialize(reportData, new JsonSerializerOptions { WriteIndented = true });
        //            var fileName = $"offer-report-{request.StartDate:yyyyMMdd}-{request.EndDate:yyyyMMdd}.json";
        //            return File(System.Text.Encoding.UTF8.GetBytes(jsonData), "application/json", fileName);
        //        }
        //        else // CSV
        //        {
        //            var csvData = ConvertOfferReportToCsv(reportData);
        //            var fileName = $"offer-report-{request.StartDate:yyyyMMdd}-{request.EndDate:yyyyMMdd}.csv";
        //            return File(System.Text.Encoding.UTF8.GetBytes(csvData), "text/csv", fileName);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error generating offer report");
        //        TempData["ErrorMessage"] = "Error generating offer report. Please try again.";
        //        return RedirectToAction(nameof(Analytics));
        //    }
        //}

        //#endregion

        //#region Helper Methods

        //private async Task PopulateJobOfferViewData()
        //{
        //    ViewBag.JobApplicants = new SelectList(
        //        await _context.JobApplicants
        //            .Include(ja => ja.JobOpening)
        //                .ThenInclude(jo => jo.JobRequisition)
        //            .Where(ja => ja.Status == ApplicantStatus.OfferStage)
        //            .Select(ja => new { ja.Id, Display = $"{ja.FullName} - {ja.JobOpening.JobRequisition.JobTitle}" })
        //            .ToListAsync(),
        //        "Id", "Display");
        //}

        //private async Task PopulateOnboardingViewData()
        //{
        //    ViewBag.Companies = new SelectList(
        //        await _context.Companies.ToListAsync(),
        //        "Id", "Name");

        //    ViewBag.Departments = new SelectList(
        //        await _context.Departments.ToListAsync(),
        //        "Id", "DepartmentName");

        //    ViewBag.Designations = new SelectList(
        //        await _context.Designations.ToListAsync(),
        //        "Id", "DesignationName");

        //    ViewBag.OnboardingTemplates = new SelectList(
        //        await _context.OnboardingTemplates.ToListAsync(),
        //        "Id", "Name");
        //}

        //private async Task CreateOfferApprovalWorkflow(JobOffer jobOffer)
        //{
        //    // Get default approval workflow for offers
        //    var workflow = await _context.ApprovalWorkflows
        //        .FirstOrDefaultAsync(aw => aw.Name == "OfferApproval" && aw.IsActive);

        //    if (workflow != null)
        //    {
        //        var approvalLevels = await _context.ApprovalLevels
        //            .Where(al => al.WorkflowId == workflow.Id)
        //            .OrderBy(al => al.Sequence)
        //            .ToListAsync();

        //        foreach (var level in approvalLevels)
        //        {
        //            var offerApproval = new OfferApproval
        //            {
        //                Id = Guid.NewGuid(),
        //                JobOfferId = jobOffer.Id,
        //                ApproverId = level.ApproverRoleId, // This would need to be mapped to actual users
        //                ApprovalLevel = level.Sequence,
        //                ApprovalStatus = ApprovalStatus.Pending,
        //                CreatedBy = GetCurrentUserId()
        //            };

        //            _context.Add(offerApproval);
        //        }
        //    }
        //}

        //private async Task<string> GenerateEmployeeNumber()
        //{
        //    var lastEmployee = await _context.Employees
        //        .OrderByDescending(e => e.EmployeeNumber)
        //        .FirstOrDefaultAsync();

        //    if (lastEmployee == null)
        //    {
        //        return "EMP001";
        //    }

        //    var lastNumber = int.Parse(lastEmployee.EmployeeNumber.Replace("EMP", ""));
        //    return $"EMP{(lastNumber + 1).ToString("D3")}";
        //}

        //private async Task<OfferReportData> GenerateOfferReportData(OfferReportRequest request)
        //{
        //    var jobOffers = await _context.JobOffers
        //        .Include(jo => jo.JobApplicant)
        //        .Include(jo => jo.OfferApprovals)
        //        .Include(jo => jo.OfferResponses)
        //        .Where(jo => jo.CreatedAt >= request.StartDate && jo.CreatedAt <= request.EndDate)
        //        .ToListAsync();

        //    var report = new OfferReportData
        //    {
        //        Period = $"{request.StartDate:yyyy-MM-dd} to {request.EndDate:yyyy-MM-dd}",
        //        GeneratedAt = DateTime.UtcNow,
        //        TotalOffers = jobOffers.Count,
        //        OffersByStatus = jobOffers.GroupBy(jo => jo.OfferStatus)
        //            .ToDictionary(g => g.Key.ToString(), g => g.Count()),
        //        Records = jobOffers.Select(jo => new OfferRecord
        //        {
        //            ApplicantName = jo.JobApplicant.FullName,
        //            OfferStatus = jo.OfferStatus.ToString(),
        //            CreatedDate = jo.CreatedAt,
        //            ExtendedDate = jo.OfferExtendedDate,
        //            ResponseDate = jo.OfferResponses.FirstOrDefault()?.RespondedAt,
        //            ApprovalCount = jo.OfferApprovals.Count(oa => oa.ApprovalStatus == ApprovalStatus.Approved)
        //        }).ToList()
        //    };

        //    return report;
        //}

        //private string ConvertOfferReportToCsv(OfferReportData reportData)
        //{
        //    var csvLines = new List<string>
        //    {
        //        "Offer Report",
        //        $"Period: {reportData.Period}",
        //        $"Generated: {reportData.GeneratedAt:yyyy-MM-dd HH:mm:ss}",
        //        ""
        //    };

        //    csvLines.Add("ApplicantName,OfferStatus,CreatedDate,ExtendedDate,ResponseDate,ApprovalCount");
        //    foreach (var record in reportData.Records)
        //    {
        //        csvLines.Add($"{record.ApplicantName},{record.OfferStatus},{record.CreatedDate:yyyy-MM-dd},{record.ExtendedDate:yyyy-MM-dd},{record.ResponseDate:yyyy-MM-dd},{record.ApprovalCount}");
        //    }

        //    csvLines.Add("");
        //    csvLines.Add($"Total Offers,{reportData.TotalOffers}");
        //    foreach (var status in reportData.OffersByStatus)
        //    {
        //        csvLines.Add($"{status.Key},{status.Value}");
        //    }

        //    return string.Join(Environment.NewLine, csvLines);
        //}

        //private Guid GetCurrentUserId()
        //{
        //    return Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());
        //}

        //#endregion
    }

    #region View Models

    public class JobOfferViewModel
    {
        [Required]
        public Guid JobApplicantId { get; set; }

        [Required]
        [Display(Name = "Designation")]
        public string Designation { get; set; }

        [Required]
        [Display(Name = "Department")]
        public string Department { get; set; }

        [Required]
        [Display(Name = "Location")]
        public string Location { get; set; }

        [Required]
        [Display(Name = "Compensation Amount")]
        public decimal CompensationAmount { get; set; }

        [Required]
        [Display(Name = "Currency")]
        public string CompensationCurrency { get; set; } = "ZAR";

        [Required]
        [Display(Name = "Start Date")]
        public DateTime StartDate { get; set; }

        [Display(Name = "Reporting Manager")]
        public string ReportingManager { get; set; }

        [Display(Name = "Offer Terms")]
        public string OfferTerms { get; set; }
    }

    public class OnboardingInitiationViewModel
    {
        [Required]
        public Guid JobOfferId { get; set; }

        [Display(Name = "Applicant Name")]
        public string ApplicantName { get; set; }

        [Required]
        [Display(Name = "Company")]
        public Guid CompanyId { get; set; }

        [Required]
        [Display(Name = "Department")]
        public Guid DepartmentId { get; set; }

        [Required]
        [Display(Name = "Designation")]
        public Guid DesignationId { get; set; }

        [Required]
        [Display(Name = "Onboarding Template")]
        public Guid OnboardingTemplateId { get; set; }

        [Required]
        [Display(Name = "Proposed Start Date")]
        public DateTime ProposedStartDate { get; set; }
    }

    public class RecruitmentAnalyticsViewModel
    {
        public int TotalOffers { get; set; }
        public int PendingOffers { get; set; }
        public int AcceptedOffers { get; set; }
        public int RejectedOffers { get; set; }
        public int ActiveOnboardings { get; set; }
        public int CompletedOnboardings { get; set; }
        public double AverageTimeToFill { get; set; }
    }

    public class OfferReportRequest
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

    public class OfferReportData
    {
        public string Period { get; set; }
        public DateTime GeneratedAt { get; set; }
        public int TotalOffers { get; set; }
        public Dictionary<string, int> OffersByStatus { get; set; } = new();
        public List<OfferRecord> Records { get; set; } = new();
    }

    public class OfferRecord
    {
        public string ApplicantName { get; set; }
        public string OfferStatus { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? ExtendedDate { get; set; }
        public DateTime? ResponseDate { get; set; }
        public int ApprovalCount { get; set; }
    }

    #endregion
}
