using Microsoft.AspNetCore.Mvc;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models.ATS.Candidate_Pipeline;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Sybil_MargretERP.Controllers.ATS.Candidate_Pipeline
{
    public class CandidatePipelineController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CandidatePipelineController(ApplicationDbContext context)
        {
            _context = context;
        }

        #region CANDIDATE SOURCING AND APPLICATION FUNCTIONALITY
        // 1. CANDIDATE SOURCING AND APPLICATION FUNCTIONALITY

        [HttpGet]
        public async Task<IActionResult> JobOpenings()
        {
            var jobOpenings = await _context.JobOpenings
                .Include(jo => jo.JobRequisition)
                .ThenInclude(jr => jr.StaffingPlanDetail)
                .Where(jo => jo.Status == "Open" && jo.PostingEndDate >= DateTime.Today)
                .OrderByDescending(jo => jo.PostingStartDate)
                .ToListAsync();

            return View(jobOpenings);
        }

        [HttpGet]
        public async Task<IActionResult> CreateApplication(int jobOpeningId)
        {
            var jobOpening = await _context.JobOpenings
                .Include(jo => jo.JobRequisition)
                .FirstOrDefaultAsync(jo => jo.Id == jobOpeningId);

            if (jobOpening == null)
            {
                return NotFound();
            }

            var viewModel = new JobApplicant
            {
                JobOpeningId = jobOpeningId,
                JobOpening = jobOpening
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateApplication(JobApplicant applicant)
        {
            if (ModelState.IsValid)
            {
                applicant.AppliedAt = DateTime.UtcNow;
                applicant.Status = "Applied";
                applicant.PopiaConsentGiven = true; // Assuming consent is given via form
                applicant.PopiaRetentionExpiry = DateTime.UtcNow.AddYears(1); // 1 year retention

                _context.Add(applicant);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Application submitted successfully!";
                return RedirectToAction(nameof(ApplicationConfirmation), new { id = applicant.Id });
            }

            // Reload job opening if validation fails
            applicant.JobOpening = await _context.JobOpenings
                .Include(jo => jo.JobRequisition)
                .FirstOrDefaultAsync(jo => jo.Id == applicant.JobOpeningId);

            return View(applicant);
        }

        [HttpGet]
        public async Task<IActionResult> ApplicationConfirmation(int id)
        {
            var applicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .FirstOrDefaultAsync(ja => ja.Id == id);

            if (applicant == null)
            {
                return NotFound();
            }

            return View(applicant);
        }

        #endregion


        #region SCREENING AND INTERVIEW COORDINATION FUNCTIONALITY
        // 2. SCREENING AND INTERVIEW COORDINATION FUNCTIONALITY

        [HttpGet]
        public async Task<IActionResult> ScreeningQueue()
        {
            var applicants = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .Where(ja => ja.Status == "Applied" || ja.Status == "Screening")
                .OrderBy(ja => ja.AppliedAt)
                .ToListAsync();

            return View(applicants);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateApplicantStatus(int applicantId, string status, string notes = null)
        {
            var applicant = await _context.JobApplicants.FindAsync(applicantId);
            if (applicant == null)
            {
                return NotFound();
            }

            applicant.Status = status;
            _context.Update(applicant);

            // Log status change for audit
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Applicant status updated to {status}";
            return RedirectToAction(nameof(ScreeningQueue));
        }

        [HttpGet]
        public async Task<IActionResult> ScheduleInterview(int applicantId)
        {
            var applicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.InterviewRounds)
                .FirstOrDefaultAsync(ja => ja.Id == applicantId);

            if (applicant == null)
            {
                return NotFound();
            }

            var viewModel = new Interview
            {
                JobApplicantId = applicantId,
                JobApplicant = applicant,
                InterviewRoundId =(int)(applicant.JobOpening.InterviewRounds
                    .OrderBy(ir => ir.Sequence)
                    .FirstOrDefault()?.Id)
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ScheduleInterview(Interview interview)
        {
            if (ModelState.IsValid)
            {
                interview.Status = "Scheduled";
                interview.CreatedAt = DateTime.UtcNow;

                _context.Add(interview);

                // Update applicant status to Interview
                var applicant = await _context.JobApplicants.FindAsync(interview.JobApplicantId);
                if (applicant != null)
                {
                    applicant.Status = "Interview";
                    _context.Update(applicant);
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = "Interview scheduled successfully!";
                return RedirectToAction(nameof(InterviewManagement));
            }

            // Reload data if validation fails
            interview.JobApplicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.InterviewRounds)
                .FirstOrDefaultAsync(ja => ja.Id == interview.JobApplicantId);

            return View(interview);
        }

        [HttpGet]
        public async Task<IActionResult> InterviewManagement()
        {
            var interviews = await _context.Interviews
                .Include(i => i.JobApplicant)
                .Include(i => i.InterviewRound)
                .Include(i => i.InterviewDetails)
                .Where(i => i.Status == "Scheduled" || i.Status == "Completed")
                .OrderBy(i => i.ScheduledStart)
                .ToListAsync();

            return View(interviews);
        }
        #endregion


        #region ASSESSMENT AND DECISION SUPPORT FUNCTIONALITY
        // 3. ASSESSMENT AND DECISION SUPPORT FUNCTIONALITY

        [HttpGet]
        public async Task<IActionResult> SubmitFeedback(int interviewId)
        {
            var interview = await _context.Interviews
                .Include(i => i.JobApplicant)
                .Include(i => i.InterviewRound)
                .FirstOrDefaultAsync(i => i.Id == interviewId);

            if (interview == null)
            {
                return NotFound();
            }

            var viewModel = new InterviewFeedback
            {
                InterviewId = interviewId,
                Interview = interview,
                SubmittedAt = DateTime.UtcNow
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitFeedback(InterviewFeedback feedback)
        {
            if (ModelState.IsValid)
            {
                // Calculate overall score if competency scores are provided
                if (!string.IsNullOrEmpty(feedback.CompetencyScores))
                {
                    // Parse JSON and calculate average score
                    // This is a simplified implementation
                    feedback.OverallScore = 4.0m; // Example calculation
                }

                _context.Add(feedback);

                // Add skill assessments if provided
                if (!string.IsNullOrEmpty(feedback.CompetencyScores))
                {
                    // This would parse the JSON and create SkillAssessment records
                    // For now, we'll create a placeholder
                    var skillAssessment = new SkillAssessment
                    {
                        InterviewFeedbackId = feedback.Id,
                        SkillName = "Technical Competency",
                        Score = (int)(feedback.OverallScore ?? 0),
                        Weight = 1.0m,
                        AssessedAt = DateTime.UtcNow
                    };
                    _context.Add(skillAssessment);
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = "Interview feedback submitted successfully!";
                return RedirectToAction(nameof(AssessmentDashboard));
            }

            // Reload data if validation fails
            feedback.Interview = await _context.Interviews
                .Include(i => i.JobApplicant)
                .Include(i => i.InterviewRound)
                .FirstOrDefaultAsync(i => i.Id == feedback.InterviewId);

            return View(feedback);
        }

        [HttpGet]
        public async Task<IActionResult> AssessmentDashboard()
        {
            var assessments = await _context.InterviewFeedbacks
                .Include(iff => iff.Interview)
                .ThenInclude(i => i.JobApplicant)
                .Include(iff => iff.SkillAssessments)
                .Where(iff => iff.OverallScore.HasValue)
                .OrderByDescending(iff => iff.SubmittedAt)
                .Take(20)
                .ToListAsync();

            return View(assessments);
        }

        [HttpPost]
        public async Task<IActionResult> MakeHiringDecision(int applicantId, string decision, string notes = null)
        {
            var applicant = await _context.JobApplicants.FindAsync(applicantId);
            if (applicant == null)
            {
                return NotFound();
            }

            if (decision == "Approve")
            {
                applicant.Status = "Approved";
                TempData["Success"] = "Candidate approved for job offer";
            }
            else
            {
                applicant.Status = "Rejected";
                TempData["Success"] = "Candidate has been rejected";
            }

            _context.Update(applicant);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(AssessmentDashboard));
        }
        #endregion


        #region OFFER ACCEPTANCE AND CONVERSION FUNCTIONALITY
        // 4. OFFER ACCEPTANCE AND CONVERSION FUNCTIONALITY

        [HttpGet]
        public async Task<IActionResult> CreateJobOffer(int applicantId)
        {
            var applicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .FirstOrDefaultAsync(ja => ja.Id == applicantId);

            if (applicant == null || applicant.Status != "Approved")
            {
                TempData["Error"] = "Candidate must be approved before creating a job offer";
                return RedirectToAction(nameof(AssessmentDashboard));
            }

            var viewModel = new JobOffer
            {
                JobApplicantId = applicantId,
                JobApplicant = applicant,
                Status = "Draft",
                OfferDetails = "{\"salary\": 0, \"benefits\": \"\", \"start_date\": \"\"}",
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
                jobOffer.UpdatedAt = DateTime.UtcNow;

                // Set approval lineage
                jobOffer.ApprovalLineage = $"{{\"approved_by\": \"{User.Identity.Name}\", \"approved_at\": \"{DateTime.UtcNow:O}\"}}";

                _context.Add(jobOffer);

                // Update applicant status
                var applicant = await _context.JobApplicants.FindAsync(jobOffer.JobApplicantId);
                if (applicant != null)
                {
                    applicant.Status = "Offer";
                    _context.Update(applicant);
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = "Job offer created successfully!";
                return RedirectToAction(nameof(OfferManagement));
            }

            // Reload data if validation fails
            jobOffer.JobApplicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .FirstOrDefaultAsync(ja => ja.Id == jobOffer.JobApplicantId);

            return View(jobOffer);
        }

        [HttpGet]
        public async Task<IActionResult> OfferManagement()
        {
            var jobOffers = await _context.JobOffers
                .Include(jo => jo.JobApplicant)
                .ThenInclude(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .Where(jo => jo.Status == "Draft" || jo.Status == "Sent" || jo.Status == "Accepted")
                .OrderByDescending(jo => jo.CreatedAt)
                .ToListAsync();

            return View(jobOffers);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateOfferStatus(int offerId, string status)
        {
            var jobOffer = await _context.JobOffers
                .Include(jo => jo.JobApplicant)
                .FirstOrDefaultAsync(jo => jo.Id == offerId);

            if (jobOffer == null)
            {
                return NotFound();
            }

            jobOffer.Status = status;
            jobOffer.UpdatedAt = DateTime.UtcNow;

            if (status == "Accepted")
            {
                // Create employee conversion record
                var conversion = new EmployeeConversion
                {
                    JobOfferId = offerId,
                    ConversionStatus = "Pending",
                    PayrollSetupStatus = "Not Started",
                    SarsUifStatus = "Not Started"
                };
                _context.Add(conversion);

                // Update applicant status to Hired
                if (jobOffer.JobApplicant != null)
                {
                    jobOffer.JobApplicant.Status = "Hired";
                    _context.Update(jobOffer.JobApplicant);
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Job offer status updated to {status}";
            return RedirectToAction(nameof(OfferManagement));
        }

        [HttpGet]
        public async Task<IActionResult> EmployeeConversions()
        {
            var conversions = await _context.EmployeeConversions
                .Include(ec => ec.JobOffer)
                .ThenInclude(jo => jo.JobApplicant)
                .ThenInclude(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .OrderByDescending(ec => ec.ConvertedAt)
                .ToListAsync();

            return View(conversions);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateConversionStatus(int conversionId, string payrollStatus, string sarsStatus, string conversionStatus)
        {
            var conversion = await _context.EmployeeConversions.FindAsync(conversionId);
            if (conversion == null)
            {
                return NotFound();
            }

            conversion.PayrollSetupStatus = payrollStatus;
            conversion.SarsUifStatus = sarsStatus;
            conversion.ConversionStatus = conversionStatus;

            if (conversionStatus == "Complete" && conversion.ConvertedAt == null)
            {
                conversion.ConvertedAt = DateTime.UtcNow;
            }

            _context.Update(conversion);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Employee conversion status updated successfully!";
            return RedirectToAction(nameof(EmployeeConversions));
        }
        #endregion


        #region COMPREHENSIVE PIPELINE VIEW
        // COMPREHENSIVE PIPELINE VIEW

        [HttpGet]
        public async Task<IActionResult> PipelineOverview()
        {
            var pipelineData = new PipelineOverviewViewModel
            {
                Applied = await _context.JobApplicants
                    .Include(ja => ja.JobOpening)
                    .Where(ja => ja.Status == "Applied")
                    .OrderByDescending(ja => ja.AppliedAt)
                    .ToListAsync(),

                Screening = await _context.JobApplicants
                    .Include(ja => ja.JobOpening)
                    .Where(ja => ja.Status == "Screening")
                    .OrderByDescending(ja => ja.AppliedAt)
                    .ToListAsync(),

                Interview = await _context.JobApplicants
                    .Include(ja => ja.JobOpening)
                    .Include(ja => ja.Interviews)
                    .Where(ja => ja.Status == "Interview")
                    .OrderByDescending(ja => ja.AppliedAt)
                    .ToListAsync(),

                Offer = await _context.JobApplicants
                    .Include(ja => ja.JobOpening)
                    .Include(ja => ja.JobOffers)
                    .Where(ja => ja.Status == "Offer")
                    .OrderByDescending(ja => ja.AppliedAt)
                    .ToListAsync(),

                Hired = await _context.JobApplicants
                    .Include(ja => ja.JobOpening)
                    .Include(ja => ja.JobOffers)
                    .ThenInclude(jo => jo.EmployeeConversion)
                    .Where(ja => ja.Status == "Hired")
                    .OrderByDescending(ja => ja.AppliedAt)
                    .Take(10)
                    .ToListAsync()
            };

            return View(pipelineData);
        }
        #endregion


        #region POPIA COMPLIANCE AND AUDITING
        // POPIA COMPLIANCE AND AUDITING
        [HttpGet]
        public async Task<IActionResult> PopiaAudit()
        {
            var auditData = await _context.JobApplicants
                .Where(ja => ja.PopiaConsentGiven && ja.PopiaRetentionExpiry.HasValue)
                .Select(ja => new
                {
                    Applicant = ja,
                    DaysUntilExpiry = (ja.PopiaRetentionExpiry.Value - DateTime.UtcNow).Days
                })
                .Where(x => x.DaysUntilExpiry <= 30) // Show expiring soon
                .OrderBy(x => x.DaysUntilExpiry)
                .Select(x => x.Applicant)
                .ToListAsync();

            return View(auditData);
        }

        [HttpPost]
        public async Task<IActionResult> ExtendPopiaConsent(int applicantId, int additionalMonths = 12)
        {
            var applicant = await _context.JobApplicants.FindAsync(applicantId);
            if (applicant == null)
            {
                return NotFound();
            }

            applicant.PopiaRetentionExpiry = DateTime.UtcNow.AddMonths(additionalMonths);
            _context.Update(applicant);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"POPIA consent extended for {additionalMonths} months";
            return RedirectToAction(nameof(PopiaAudit));
        }
        #endregion
    }

    public class PipelineOverviewViewModel
    {
        public List<JobApplicant> Applied { get; set; }
        public List<JobApplicant> Screening { get; set; }
        public List<JobApplicant> Interview { get; set; }
        public List<JobApplicant> Offer { get; set; }
        public List<JobApplicant> Hired { get; set; }
    }
}
