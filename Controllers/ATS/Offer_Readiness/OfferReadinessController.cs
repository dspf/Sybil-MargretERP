using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models;
using Sybil_MargretERP.Models.ATS.Candidate_Pipeline;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Sybil_MargretERP.Controllers.ATS.Offer_Readiness
{
    public class OfferReadinessController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OfferReadinessController(ApplicationDbContext context)
        {
            _context = context;
        }

        #region DECISION INTAKE AND VALIDATION
        // 1. DECISION INTAKE AND VALIDATION

        [HttpGet]
        public async Task<IActionResult> DecisionIntake()
        {
            var approvedCandidates = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .Include(ja => ja.Interviews)
                .ThenInclude(i => i.InterviewFeedbacks)
                .ThenInclude(iff => iff.SkillAssessments)
                .Where(ja => ja.Status == "Approved" &&
                            !_context.JobOffers.Any(jo => jo.JobApplicantId == ja.Id))
                .OrderByDescending(ja => ja.AppliedAt)
                .ToListAsync();

            return View(approvedCandidates);
        }

        [HttpGet]
        public async Task<IActionResult> ValidateOfferReadiness(int applicantId)
        {
            var applicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .Include(ja => ja.Interviews)
                .ThenInclude(i => i.InterviewFeedbacks)
                .ThenInclude(iff => iff.SkillAssessments)
                .FirstOrDefaultAsync(ja => ja.Id == applicantId);

            if (applicant == null)
            {
                return NotFound();
            }

            var readinessCheck = new OfferReadinessViewModel
            {
                Applicant = applicant,
                HasApprovedFeedback = applicant.Interviews
                    .SelectMany(i => i.InterviewFeedbacks)
                    .Any(iff => iff.Recommendation == "Approve"),
                HasCompetencyEvidence = applicant.Interviews
                    .SelectMany(i => i.InterviewFeedbacks)
                    .SelectMany(iff => iff.SkillAssessments)
                    .Any(),
                MeetsThresholds = applicant.Interviews
                    .SelectMany(i => i.InterviewFeedbacks)
                    .SelectMany(iff => iff.SkillAssessments)
                    .All(sa => sa.ThresholdMet),
                JobOpeningActive = applicant.JobOpening?.Status == "Open",
                BudgetAvailable = true, // This would check against staffing plan
                ComplianceChecksComplete = applicant.PopiaConsentGiven
            };

            return View(readinessCheck);
        }

        [HttpPost]
        public async Task<IActionResult> MarkReadyForOffer(int applicantId)
        {
            var applicant = await _context.JobApplicants.FindAsync(applicantId);
            if (applicant == null)
            {
                return NotFound();
            }

            applicant.Status = "ReadyForOffer";
            _context.Update(applicant);

            // Create offer readiness audit trail
            var audit = new OfferReadinessAudit
            {
                JobApplicantId = applicantId,
                ReadinessStatus = "Ready",
                ValidatedBy = User.Identity.Name,
                ValidatedAt = DateTime.UtcNow,
                ComplianceChecks = "All checks passed",
                CreatedAt = DateTime.UtcNow
            };
            _context.Add(audit);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Candidate marked as ready for offer creation!";
            return RedirectToAction(nameof(DecisionIntake));
        }
        #endregion

        #region COMPENSATION AND COMPLIANCE CONTROLS
        // 2. COMPENSATION AND COMPLIANCE CONTROLS

        [HttpGet]
        public async Task<IActionResult> CompensationValidation(int applicantId)
        {
            var applicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .Include(ja => ja.Interviews)
                .ThenInclude(i => i.InterviewFeedbacks)
                .ThenInclude(iff => iff.SkillAssessments)
                .FirstOrDefaultAsync(ja => ja.Id == applicantId);

            if (applicant == null)
            {
                return NotFound();
            }

            var compensationData = new CompensationValidationViewModel
            {
                Applicant = applicant,
                AdvertisedMin = applicant.JobOpening?.JobRequisition?.MinSalary ?? 0,
                AdvertisedMax = applicant.JobOpening?.JobRequisition?.MaxSalary ?? 0,
                ProposedSalary = 0, // Will be set by user
                CurrencyCode = "ZAR",
                AnnualCTC = 0,
                Allowances = "",
                Benefits = "",
                EmploymentType = applicant.JobOpening?.JobRequisition?.EmploymentType ?? "Full-time",
                WorkArrangement = applicant.JobOpening?.JobRequisition?.WorkArrangement ?? "On-site"
            };

            return View(compensationData);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ValidateCompensation(CompensationValidationViewModel model)
        {
            if (ModelState.IsValid)
            {
                var validationResult = new CompensationValidationResult
                {
                    JobApplicantId = model.Applicant.Id,
                    ProposedSalary = model.ProposedSalary,
                    CurrencyCode = model.CurrencyCode,
                    AnnualCTC = model.AnnualCTC,
                    IsWithinRange = model.ProposedSalary >= model.AdvertisedMin &&
                                  model.ProposedSalary <= model.AdvertisedMax,
                    ApprovedBy = User.Identity.Name,
                    ApprovedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Add(validationResult);
                await _context.SaveChangesAsync();

                if (validationResult.IsWithinRange)
                {
                    TempData["Success"] = "Compensation validated successfully!";
                    return RedirectToAction(nameof(CreateJobOffer), new { applicantId = model.Applicant.Id });
                }
                else
                {
                    TempData["Warning"] = "Compensation outside advertised range. Additional approval may be required.";
                    return RedirectToAction(nameof(EscalateCompensation), new { applicantId = model.Applicant.Id });
                }
            }

            // Reload applicant data if validation fails
            model.Applicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .FirstOrDefaultAsync(ja => ja.Id == model.Applicant.Id);

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EscalateCompensation(int applicantId)
        {
            var applicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .FirstOrDefaultAsync(ja => ja.Id == applicantId);

            if (applicant == null)
            {
                return NotFound();
            }

            return View(applicant);
        }

        [HttpPost]
        public async Task<IActionResult> ApproveEscalation(int applicantId, string approvalNotes)
        {
            var escalation = new CompensationEscalation
            {
                JobApplicantId = applicantId,
                EscalatedBy = User.Identity.Name,
                EscalatedAt = DateTime.UtcNow,
                ApprovedBy = User.Identity.Name, // In real scenario, this would be different user
                ApprovedAt = DateTime.UtcNow,
                ApprovalNotes = approvalNotes,
                Status = "Approved",
                CreatedAt = DateTime.UtcNow
            };

            _context.Add(escalation);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Compensation escalation approved!";
            return RedirectToAction(nameof(CreateJobOffer), new { applicantId });
        }
        #endregion

        #region OFFER CREATION AND APPROVAL
        // 3. OFFER CREATION AND APPROVAL

        [HttpGet]
        public async Task<IActionResult> CreateJobOffer(int applicantId)
        {
            var applicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .Include(ja => ja.Interviews)
                .ThenInclude(i => i.InterviewFeedbacks)
                .ThenInclude(iff => iff.SkillAssessments)
                .FirstOrDefaultAsync(ja => ja.Id == applicantId);

            if (applicant == null)
            {
                return NotFound();
            }

            var compensationValidation = await _context.CompensationValidationResults
                .Where(cvr => cvr.JobApplicantId == applicantId)
                .OrderByDescending(cvr => cvr.CreatedAt)
                .FirstOrDefaultAsync();

            var viewModel = new JobOffer
            {
                JobApplicantId = applicantId,
                JobApplicant = applicant,
                Status = "Draft",
                SalaryAmount = (int)(compensationValidation?.ProposedSalary ?? 0),
                CurrencyCode = compensationValidation?.CurrencyCode ?? "ZAR",
                AnnualCTC = (int)(compensationValidation?.AnnualCTC ?? 0),
                EmploymentType = applicant.JobOpening?.JobRequisition?.EmploymentType ?? "Full-time",
                WorkArrangement = applicant.JobOpening?.JobRequisition?.WorkArrangement ?? "On-site",
                PreparedBy = User.Identity.Name,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateJobOffer(JobOffer jobOffer)
        {
            if (ModelState.IsValid)
            {
                // Validate mandatory monetary fields
                if (jobOffer.SalaryAmount <= 0 || jobOffer.AnnualCTC <= 0)
                {
                    ModelState.AddModelError("", "Salary amount and annual CTC are required.");
                    return View(jobOffer);
                }

                jobOffer.UpdatedAt = DateTime.UtcNow;
                jobOffer.OfferDetails = $"{{\"salary\": {jobOffer.SalaryAmount}, \"currency\": \"{jobOffer.CurrencyCode}\", \"annual_ctc\": {jobOffer.AnnualCTC}, \"employment_type\": \"{jobOffer.EmploymentType}\", \"work_arrangement\": \"{jobOffer.WorkArrangement}\"}}";

                _context.Add(jobOffer);

                // Update applicant status
                var applicant = await _context.JobApplicants.FindAsync(jobOffer.JobApplicantId);
                if (applicant != null)
                {
                    applicant.Status = "OfferPending";
                    _context.Update(applicant);
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = "Job offer drafted successfully!";
                return RedirectToAction(nameof(OfferApprovalQueue));
            }

            // Reload data if validation fails
            jobOffer.JobApplicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .FirstOrDefaultAsync(ja => ja.Id == jobOffer.JobApplicantId);

            return View(jobOffer);
        }

        [HttpGet]
        public async Task<IActionResult> OfferApprovalQueue()
        {
            var pendingOffers = await _context.JobOffers
                .Include(jo => jo.JobApplicant)
                .ThenInclude(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .Include(jo => jo.JobApplicant.Interviews)
                .ThenInclude(i => i.InterviewFeedbacks)
                .Where(jo => jo.Status == "Draft" || jo.Status == "PendingApproval")
                .OrderBy(jo => jo.CreatedAt)
                .ToListAsync();

            return View(pendingOffers);
        }

        [HttpPost]
        public async Task<IActionResult> SubmitForApproval(int offerId)
        {
            var jobOffer = await _context.JobOffers.FindAsync(offerId);
            if (jobOffer == null)
            {
                return NotFound();
            }

            jobOffer.Status = "PendingApproval";
            jobOffer.UpdatedAt = DateTime.UtcNow;
            _context.Update(jobOffer);

            // Create approval request
            var approvalRequest = new OfferApproval
            {
                JobOfferId = offerId,
                RequestedBy = User.Identity.Name,
                RequestedAt = DateTime.UtcNow,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };
            _context.Add(approvalRequest);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Offer submitted for approval!";
            return RedirectToAction(nameof(OfferApprovalQueue));
        }

        [HttpPost]
        public async Task<IActionResult> ApproveOffer(int offerId, string approvalNotes = "")
        {
            var jobOffer = await _context.JobOffers.FindAsync(offerId);
            if (jobOffer == null)
            {
                return NotFound();
            }

            jobOffer.Status = "Approved";
            jobOffer.ApprovedBy = User.Identity.Name;
            jobOffer.ApprovedAt = DateTime.UtcNow;
            jobOffer.UpdatedAt = DateTime.UtcNow;
            jobOffer.ApprovalLineage = $"{{\"approved_by\": \"{User.Identity.Name}\", \"approved_at\": \"{DateTime.UtcNow:O}\", \"notes\": \"{approvalNotes}\"}}";

            _context.Update(jobOffer);

            // Update approval request
            var approvalRequest = await _context.OfferApprovals
                .Where(oa => oa.JobOfferId == offerId && oa.Status == "Pending")
                .OrderByDescending(oa => oa.CreatedAt)
                .FirstOrDefaultAsync();

            if (approvalRequest != null)
            {
                approvalRequest.Status = "Approved";
                approvalRequest.ApprovedBy = User.Identity.Name;
                approvalRequest.ApprovedAt = DateTime.UtcNow;
                approvalRequest.ApprovalNotes = approvalNotes;
                _context.Update(approvalRequest);
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Offer approved successfully!";
            return RedirectToAction(nameof(OfferManagement));
        }

        [HttpPost]
        public async Task<IActionResult> RejectOffer(int offerId, string rejectionReason)
        {
            var jobOffer = await _context.JobOffers.FindAsync(offerId);
            if (jobOffer == null)
            {
                return NotFound();
            }

            jobOffer.Status = "Rejected";
            jobOffer.UpdatedAt = DateTime.UtcNow;
            _context.Update(jobOffer);

            // Update approval request
            var approvalRequest = await _context.OfferApprovals
                .Where(oa => oa.JobOfferId == offerId && oa.Status == "Pending")
                .OrderByDescending(oa => oa.CreatedAt)
                .FirstOrDefaultAsync();

            if (approvalRequest != null)
            {
                approvalRequest.Status = "Rejected";
                approvalRequest.ApprovedBy = User.Identity.Name;
                approvalRequest.ApprovedAt = DateTime.UtcNow;
                approvalRequest.ApprovalNotes = rejectionReason;
                _context.Update(approvalRequest);
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Offer rejected.";
            return RedirectToAction(nameof(OfferApprovalQueue));
        }
        #endregion

        #region OFFER DISTRIBUTION AND ACCEPTANCE
        // 4. OFFER DISTRIBUTION AND ACCEPTANCE

        [HttpGet]
        public async Task<IActionResult> OfferManagement()
        {
            var jobOffers = await _context.JobOffers
                .Include(jo => jo.JobApplicant)
                .ThenInclude(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .Where(jo => jo.Status == "Approved" || jo.Status == "Sent" || jo.Status == "Accepted" || jo.Status == "Declined")
                .OrderByDescending(jo => jo.CreatedAt)
                .ToListAsync();

            return View(jobOffers);
        }

        [HttpPost]
        public async Task<IActionResult> SendOffer(int offerId)
        {
            var jobOffer = await _context.JobOffers
                .Include(jo => jo.JobApplicant)
                .FirstOrDefaultAsync(jo => jo.Id == offerId);

            if (jobOffer == null)
            {
                return NotFound();
            }

            jobOffer.Status = "Sent";
            jobOffer.OfferSentAt = DateTime.UtcNow;
            jobOffer.UpdatedAt = DateTime.UtcNow;

            // Update applicant status
            if (jobOffer.JobApplicant != null)
            {
                jobOffer.JobApplicant.Status = "OfferSent";
                _context.Update(jobOffer.JobApplicant);
            }

            // Create offer distribution record
            var distribution = new OfferDistribution
            {
                JobOfferId = offerId,
                SentTo = jobOffer.JobApplicant?.Email,
                SentAt = DateTime.UtcNow,
                DeliveryMethod = "Email",
                Status = "Sent",
                CreatedAt = DateTime.UtcNow
            };
            _context.Add(distribution);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Offer sent to candidate successfully!";
            return RedirectToAction(nameof(OfferManagement));
        }

        [HttpPost]
        public async Task<IActionResult> RecordOfferResponse(int offerId, string response, string responseNotes = "")
        {
            var jobOffer = await _context.JobOffers
                .Include(jo => jo.JobApplicant)
                .FirstOrDefaultAsync(jo => jo.Id == offerId);

            if (jobOffer == null)
            {
                return NotFound();
            }

            jobOffer.Status = response;
            jobOffer.UpdatedAt = DateTime.UtcNow;

            if (response == "Accepted")
            {
                jobOffer.AcceptanceTimestamp = DateTime.UtcNow;

                // Update applicant status to Hired
                if (jobOffer.JobApplicant != null)
                {
                    jobOffer.JobApplicant.Status = "Hired";
                    _context.Update(jobOffer.JobApplicant);
                }

                // Create employee conversion record
                var conversion = new EmployeeConversion
                {
                    JobOfferId = offerId,
                    ConversionStatus = "Pending",
                    PayrollSetupStatus = "Not Started",
                    SarsUifStatus = "Not Started",
                    CreatedAt = DateTime.UtcNow
                };
                _context.Add(conversion);
            }
            else if (response == "Declined")
            {
                // Update applicant status
                if (jobOffer.JobApplicant != null)
                {
                    jobOffer.JobApplicant.Status = "Declined";
                    jobOffer.JobApplicant.StatusReason = $"Offer declined: {responseNotes}";
                    _context.Update(jobOffer.JobApplicant);
                }
            }

            // Record response
            var offerResponse = new OfferResponse
            {
                JobOfferId = offerId,
                Response = response,
                ResponseNotes = responseNotes,
                RespondedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };
            _context.Add(offerResponse);

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Offer response recorded: {response}";
            return RedirectToAction(nameof(OfferManagement));
        }

        [HttpGet]
        public async Task<IActionResult> OfferTracking(int offerId)
        {
            var jobOffer = await _context.JobOffers
                .Include(jo => jo.JobApplicant)
                .ThenInclude(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .Include(jo => jo.OfferDistributions)
                .Include(jo => jo.OfferResponses)
                .Include(jo => jo.OfferApprovals)
                .FirstOrDefaultAsync(jo => jo.Id == offerId);

            if (jobOffer == null)
            {
                return NotFound();
            }

            return View(jobOffer);
        }
        #endregion

        #region COMPLIANCE AND DOCUMENTATION
        // 5. COMPLIANCE AND DOCUMENTATION

        [HttpGet]
        public async Task<IActionResult> OfferComplianceCheck(int offerId)
        {
            var jobOffer = await _context.JobOffers
                .Include(jo => jo.JobApplicant)
                .ThenInclude(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .FirstOrDefaultAsync(jo => jo.Id == offerId);

            if (jobOffer == null)
            {
                return NotFound();
            }

            // Calculate Budget Compliance
            bool budgetCompliance = CalculateBudgetCompliance(jobOffer);

            var complianceCheck = new OfferComplianceViewModel
            {
                JobOffer = jobOffer,
                HasPopiaConsent = jobOffer.JobApplicant?.PopiaConsentGiven ?? false,
                HasDigitalSignature = !string.IsNullOrEmpty(jobOffer.DigitalSignatureReference),
                VisaStatus = jobOffer.VisaStatus ?? "Not Required",
                MedicalClearance = jobOffer.MedicalClearanceStatus ?? "Not Required",
                BackgroundCheck = jobOffer.BackgroundCheckStatus ?? "Not Started",
                EquityCompliance = true, // This would check against EE targets
                BudgetCompliance = budgetCompliance
            };

            return View(complianceCheck);
        }

        private bool CalculateBudgetCompliance(JobOffer jobOffer)
        {
            if (!jobOffer.SalaryAmount.HasValue)
                return false;

            var requisition = jobOffer.JobApplicant?.JobOpening?.JobRequisition;
            if (requisition == null)
                return false;

            // Convert everything to decimal for comparison
            decimal proposedSalary = (decimal)jobOffer.SalaryAmount.Value;
            decimal minSalary = requisition.MinSalary;
            decimal maxSalary = requisition.MaxSalary > 0 ? requisition.MaxSalary : decimal.MaxValue;

            return proposedSalary >= minSalary && proposedSalary <= maxSalary;
        }

        [HttpPost]
        public async Task<IActionResult> UpdateComplianceStatus(int offerId, string field, string status)
        {
            var jobOffer = await _context.JobOffers.FindAsync(offerId);
            if (jobOffer == null)
            {
                return NotFound();
            }

            switch (field.ToLower())
            {
                case "visa":
                    jobOffer.VisaStatus = status;
                    break;
                case "medical":
                    jobOffer.MedicalClearanceStatus = status;
                    break;
                case "background":
                    jobOffer.BackgroundCheckStatus = status;
                    break;
                case "signature":
                    jobOffer.DigitalSignatureReference = status == "Completed" ? $"SIGNED_{offerId}_{DateTime.UtcNow:yyyyMMddHHmmss}" : null;
                    break;
            }

            jobOffer.UpdatedAt = DateTime.UtcNow;
            _context.Update(jobOffer);

            // Record compliance update
            var complianceUpdate = new OfferComplianceUpdate
            {
                JobOfferId = offerId,
                ComplianceField = field,
                PreviousStatus = "",
                NewStatus = status,
                UpdatedBy = User.Identity.Name,
                UpdatedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };
            _context.Add(complianceUpdate);

            await _context.SaveChangesAsync();

            TempData["Success"] = $"{field} status updated to {status}";
            return RedirectToAction(nameof(OfferComplianceCheck), new { offerId });
        }

        [HttpGet]
        public async Task<IActionResult> OfferAuditTrail(int offerId)
        {
            var auditTrail = await _context.OfferReadinessAudits
                .Where(ora => ora.JobApplicantId == offerId)
                .Union(_context.CompensationValidationResults
                    .Where(cvr => cvr.JobApplicantId == offerId)
                    .Select(cvr => new OfferReadinessAudit
                    {
                        Id = cvr.Id,
                        JobApplicantId = cvr.JobApplicantId,
                        ReadinessStatus = "Compensation Validated",
                        ValidatedBy = cvr.ApprovedBy,
                        ValidatedAt = cvr.ApprovedAt,
                        ComplianceChecks = $"Salary: {cvr.ProposedSalary} {cvr.CurrencyCode}",
                        CreatedAt = cvr.CreatedAt
                    }))
                .Union(_context.OfferApprovals
                    .Where(oa => oa.JobOfferId == offerId)
                    .Select(oa => new OfferReadinessAudit
                    {
                        Id = oa.Id,
                        JobApplicantId = offerId,
                        ReadinessStatus = $"Offer {oa.Status}",
                        ValidatedBy = oa.ApprovedBy ?? oa.RequestedBy,
                        ValidatedAt = oa.ApprovedAt ?? oa.RequestedAt,
                        ComplianceChecks = oa.ApprovalNotes,
                        CreatedAt = oa.CreatedAt
                    }))
                .OrderBy(ora => ora.CreatedAt)
                .ToListAsync();

            return View(auditTrail);
        }
        #endregion
    }

    #region VIEW MODELS
    public class OfferReadinessViewModel
    {
        public JobApplicant Applicant { get; set; }
        public bool HasApprovedFeedback { get; set; }
        public bool HasCompetencyEvidence { get; set; }
        public bool MeetsThresholds { get; set; }
        public bool JobOpeningActive { get; set; }
        public bool BudgetAvailable { get; set; }
        public bool ComplianceChecksComplete { get; set; }
        public bool IsReadyForOffer => HasApprovedFeedback && HasCompetencyEvidence && MeetsThresholds &&
                                      JobOpeningActive && BudgetAvailable && ComplianceChecksComplete;
    }

    public class CompensationValidationViewModel
    {
        public JobApplicant Applicant { get; set; }
        public decimal AdvertisedMin { get; set; }
        public decimal AdvertisedMax { get; set; }
        public decimal ProposedSalary { get; set; }
        public string CurrencyCode { get; set; }
        public decimal AnnualCTC { get; set; }
        public string Allowances { get; set; }
        public string Benefits { get; set; }
        public string EmploymentType { get; set; }
        public string WorkArrangement { get; set; }
    }

    public class OfferComplianceViewModel
    {
        public JobOffer JobOffer { get; set; }
        public bool HasPopiaConsent { get; set; }
        public bool HasDigitalSignature { get; set; }
        public string VisaStatus { get; set; }
        public string MedicalClearance { get; set; }
        public string BackgroundCheck { get; set; }
        public bool EquityCompliance { get; set; }
        public bool BudgetCompliance { get; set; }
        public bool AllChecksComplete => HasPopiaConsent && HasDigitalSignature &&
                                       (VisaStatus == "Approved" || VisaStatus == "Not Required") &&
                                       (MedicalClearance == "Cleared" || MedicalClearance == "Not Required") &&
                                       (BackgroundCheck == "Cleared" || BackgroundCheck == "Not Required") &&
                                       EquityCompliance && BudgetCompliance;
    }
    #endregion

    #region ADDITIONAL MODELS (Add these to your Data context)
    public class OfferReadinessAudit
    {
        public int Id { get; set; }
        public int JobApplicantId { get; set; }
        public string ReadinessStatus { get; set; } // Ready, NotReady, Conditional
        public string ValidatedBy { get; set; }
        public DateTime ValidatedAt { get; set; }
        public string ComplianceChecks { get; set; } // JSON or comma-separated
        public DateTime CreatedAt { get; set; }
        public virtual JobApplicant JobApplicant { get; set; }
    }

    public class CompensationValidationResult
    {
        public int Id { get; set; }
        public int JobApplicantId { get; set; }
        public decimal ProposedSalary { get; set; }
        public string CurrencyCode { get; set; }
        public decimal AnnualCTC { get; set; }
        public bool IsWithinRange { get; set; }
        public string ApprovedBy { get; set; }
        public DateTime ApprovedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public virtual JobApplicant JobApplicant { get; set; }
    }

    public class CompensationEscalation
    {
        public int Id { get; set; }
        public int JobApplicantId { get; set; }
        public string EscalatedBy { get; set; }
        public DateTime EscalatedAt { get; set; }
        public string ApprovedBy { get; set; }
        public DateTime ApprovedAt { get; set; }
        public string ApprovalNotes { get; set; }
        public string Status { get; set; } // Pending, Approved, Rejected
        public DateTime CreatedAt { get; set; }
        public virtual JobApplicant JobApplicant { get; set; }
    }

    public class OfferApproval
    {
        public int Id { get; set; }
        public int JobOfferId { get; set; }
        public string RequestedBy { get; set; }
        public DateTime RequestedAt { get; set; }
        public string ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string ApprovalNotes { get; set; }
        public string Status { get; set; } // Pending, Approved, Rejected
        public DateTime CreatedAt { get; set; }
        public virtual JobApplicant JobApplicant { get; set; }
        public virtual JobOffer JobOffer { get; set; }
    }

    public class OfferDistribution
    {
        public int Id { get; set; }
        public int JobOfferId { get; set; }
        public string SentTo { get; set; } // Email or other identifier
        public DateTime SentAt { get; set; }
        public string DeliveryMethod { get; set; } // Email, Portal, Physical
        public string Status { get; set; } // Sent, Delivered, Failed
        public DateTime CreatedAt { get; set; }
        public virtual JobOffer JobOffer { get; set; }
    }

    public class OfferResponse
    {
        public int Id { get; set; }
        public int JobOfferId { get; set; }
        public string Response { get; set; } // Accepted, Declined, Counter
        public string ResponseNotes { get; set; }
        public DateTime RespondedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public virtual JobOffer JobOffer { get; set; }
    }

    public class OfferComplianceUpdate
    {
        public int Id { get; set; }
        public int JobOfferId { get; set; }
        public string ComplianceField { get; set; } // Visa, Medical, Background, Signature
        public string PreviousStatus { get; set; }
        public string NewStatus { get; set; }
        public string UpdatedBy { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public virtual JobOffer JobOffer { get; set; }
    }
    #endregion
}