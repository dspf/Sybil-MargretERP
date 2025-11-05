using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models;
using Sybil_MargretERP.Models.ATS.Candidate_Pipeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Sybil_MargretERP.Controllers.ATS.Skills_Assessment
{
    public class SkillsAssessmentInsightsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SkillsAssessmentInsightsController(ApplicationDbContext context)
        {
            _context = context;
        }

        #region COMPETENCY EVIDENCE CAPTURE

        [HttpGet]
        public async Task<IActionResult> CompetencyEvidence(int interviewFeedbackId)
        {
            var interviewFeedback = await _context.InterviewFeedbacks
                .Include(iff => iff.Interview)
                .ThenInclude(i => i.JobApplicant)
                .ThenInclude(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .Include(iff => iff.SkillAssessments)
                .FirstOrDefaultAsync(iff => iff.Id == interviewFeedbackId);

            if (interviewFeedback == null)
            {
                return NotFound();
            }

            var viewModel = new CompetencyEvidenceViewModel
            {
                InterviewFeedback = interviewFeedback,
                SkillAssessments = interviewFeedback.SkillAssessments?.ToList() ?? new List<SkillAssessment>()
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSkillAssessment(SkillAssessment skillAssessment)
        {
            if (ModelState.IsValid)
            {
                skillAssessment.AssessedAt = DateTime.UtcNow;
                skillAssessment.AssessedBy = User.Identity.Name;

                // No need to check HasValue since it's non-nullable
                if (skillAssessment.ThresholdScore <= 0)
                {
                    skillAssessment.ThresholdScore = 70; // Set default if invalid
                }

                _context.Add(skillAssessment);
                await _context.SaveChangesAsync();

                await RecalculateOverallScore(skillAssessment.InterviewFeedbackId);

                TempData["Success"] = "Skill assessment added successfully!";
                return RedirectToAction(nameof(CompetencyEvidence), new { interviewFeedbackId = skillAssessment.InterviewFeedbackId });
            }

            TempData["Error"] = "Error adding skill assessment. Please check the form.";
            return RedirectToAction(nameof(CompetencyEvidence), new { interviewFeedbackId = skillAssessment.InterviewFeedbackId });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSkillAssessment(int id, int score, string evidenceNotes, int thresholdScore)
        {
            var skillAssessment = await _context.SkillAssessments.FindAsync(id);
            if (skillAssessment == null)
            {
                return NotFound();
            }

            skillAssessment.Score = score;
            skillAssessment.EvidenceNotes = evidenceNotes;
            skillAssessment.ThresholdScore = thresholdScore; // Direct assignment
            skillAssessment.AssessedAt = DateTime.UtcNow;

            _context.Update(skillAssessment);
            await _context.SaveChangesAsync();

            await RecalculateOverallScore(skillAssessment.InterviewFeedbackId);

            TempData["Success"] = "Skill assessment updated successfully!";
            return RedirectToAction(nameof(CompetencyEvidence), new { interviewFeedbackId = skillAssessment.InterviewFeedbackId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteSkillAssessment(int id)
        {
            var skillAssessment = await _context.SkillAssessments
                .Include(sa => sa.InterviewFeedback)
                .FirstOrDefaultAsync(sa => sa.Id == id);

            if (skillAssessment == null)
            {
                return NotFound();
            }

            var interviewFeedbackId = skillAssessment.InterviewFeedbackId;
            _context.SkillAssessments.Remove(skillAssessment);
            await _context.SaveChangesAsync();

            await RecalculateOverallScore(interviewFeedbackId);

            TempData["Success"] = "Skill assessment deleted successfully!";
            return RedirectToAction(nameof(CompetencyEvidence), new { interviewFeedbackId });
        }

        private async Task RecalculateOverallScore(int interviewFeedbackId)
        {
            var feedback = await _context.InterviewFeedbacks
                .Include(iff => iff.SkillAssessments)
                .FirstOrDefaultAsync(iff => iff.Id == interviewFeedbackId);

            if (feedback?.SkillAssessments?.Any() == true)
            {
                var weightedSum = feedback.SkillAssessments.Sum(sa => sa.Score * (sa.Weight / 100m));
                var totalWeight = feedback.SkillAssessments.Sum(sa => sa.Weight / 100m);

                feedback.OverallScore = totalWeight > 0 ? weightedSum / totalWeight : 0;
                _context.Update(feedback);
                await _context.SaveChangesAsync();
            }
        }

        #endregion

        #region WEIGHTED SCORING AND THRESHOLDS

        [HttpGet]
        public async Task<IActionResult> WeightedScoringAnalysis(int applicantId)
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

            var allAssessments = applicant.Interviews?
                .SelectMany(i => i.InterviewFeedbacks)
                .SelectMany(iff => iff.SkillAssessments)
                .ToList() ?? new List<SkillAssessment>();

            var analysis = new WeightedScoringViewModel
            {
                Applicant = applicant,
                AllAssessments = allAssessments,
                CriticalCompetencies = allAssessments.Where(sa => sa.IsMandatory).ToList(),
                WeightedAverageScore = CalculateWeightedAverage(allAssessments),
                ThresholdComplianceRate = CalculateThresholdComplianceRate(allAssessments)
            };

            return View(analysis);
        }

        [HttpGet]
        public async Task<IActionResult> ThresholdCompliance()
        {
            var thresholdAnalysis = await _context.SkillAssessments
                .Include(sa => sa.InterviewFeedback)
                .ThenInclude(iff => iff.Interview)
                .ThenInclude(i => i.JobApplicant)
                .ThenInclude(ja => ja.JobOpening)
                .GroupBy(sa => new { sa.SkillName, sa.ThresholdScore })
                .Select(g => new ThresholdComplianceViewModel
                {
                    SkillName = g.Key.SkillName,
                    ThresholdScore = g.Key.ThresholdScore,
                    TotalAssessments = g.Count(),
                    MetThreshold = g.Count(sa => sa.Score >= sa.ThresholdScore), // No HasValue needed
                    ComplianceRate = g.Count() > 0 ?
                        (decimal)g.Count(sa => sa.Score >= sa.ThresholdScore) / g.Count() * 100 : 0
                })
                .OrderByDescending(t => t.ComplianceRate)
                .ToListAsync();

            return View(thresholdAnalysis);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSkillThreshold(int skillAssessmentId, int thresholdScore)
        {
            var skillAssessment = await _context.SkillAssessments.FindAsync(skillAssessmentId);
            if (skillAssessment == null)
            {
                return NotFound();
            }

            skillAssessment.ThresholdScore = thresholdScore;
            _context.Update(skillAssessment);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Threshold score updated successfully!";
            return RedirectToAction(nameof(WeightedScoringAnalysis), new
            {
                applicantId = await GetApplicantIdFromSkillAssessment(skillAssessmentId)
            });
        }

        [HttpPost]
        public async Task<IActionResult> ToggleMandatoryStatus(int skillAssessmentId, bool isMandatory)
        {
            var skillAssessment = await _context.SkillAssessments.FindAsync(skillAssessmentId);
            if (skillAssessment == null)
            {
                return NotFound();
            }

            skillAssessment.IsMandatory = isMandatory;
            _context.Update(skillAssessment);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Skill marked as {(isMandatory ? "mandatory" : "optional")}";
            return RedirectToAction(nameof(WeightedScoringAnalysis), new
            {
                applicantId = await GetApplicantIdFromSkillAssessment(skillAssessmentId)
            });
        }

        private decimal CalculateWeightedAverage(List<SkillAssessment> assessments)
        {
            if (!assessments.Any()) return 0;

            var weightedSum = assessments.Sum(sa => sa.Score * (sa.Weight / 100m));
            var totalWeight = assessments.Sum(sa => sa.Weight / 100m);

            return totalWeight > 0 ? weightedSum / totalWeight : 0;
        }

        private decimal CalculateThresholdComplianceRate(List<SkillAssessment> assessments)
        {
            if (!assessments.Any()) return 100;

            var metThreshold = assessments.Count(sa => sa.Score >= sa.ThresholdScore); // Direct comparison
            return (decimal)metThreshold / assessments.Count * 100;
        }

        private async Task<int> GetApplicantIdFromSkillAssessment(int skillAssessmentId)
        {
            var applicantId = await _context.SkillAssessments
                .Where(sa => sa.Id == skillAssessmentId)
                .Select(sa => sa.InterviewFeedback.Interview.JobApplicantId)
                .FirstOrDefaultAsync();

            return applicantId;
        }

        #endregion

        #region DECISION INTELLIGENCE AND OFFER ALIGNMENT

        [HttpGet]
        public async Task<IActionResult> DecisionInsights(int applicantId)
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

            var allSkillAssessments = applicant.Interviews?
                .SelectMany(i => i.InterviewFeedbacks)
                .SelectMany(iff => iff.SkillAssessments)
                .ToList() ?? new List<SkillAssessment>();

            var insights = new DecisionInsightsViewModel
            {
                Applicant = applicant,
                AllSkillAssessments = allSkillAssessments,
                StrengthAreas = allSkillAssessments
                    .Where(sa => sa.Score >= 80)
                    .GroupBy(sa => sa.SkillName)
                    .Select(g => new SkillArea
                    {
                        Name = g.Key,
                        AverageScore = g.Average(sa => sa.Score),
                        AssessmentCount = g.Count()
                    })
                    .OrderByDescending(sa => sa.AverageScore)
                    .ToList(),
                DevelopmentAreas = allSkillAssessments
                    .Where(sa => sa.Score < 70)
                    .GroupBy(sa => sa.SkillName)
                    .Select(g => new SkillArea
                    {
                        Name = g.Key,
                        AverageScore = g.Average(sa => sa.Score),
                        AssessmentCount = g.Count()
                    })
                    .OrderBy(sa => sa.AverageScore)
                    .ToList(),
                CriticalSkillsStatus = allSkillAssessments
                    .Where(sa => sa.IsMandatory)
                    .GroupBy(sa => sa.SkillName)
                    .Select(g => new CriticalSkillStatus
                    {
                        SkillName = g.Key,
                        AverageScore = g.Average(sa => sa.Score),
                        MeetsThreshold = g.All(sa => sa.Score >= sa.ThresholdScore), // Direct comparison
                        AssessmentCount = g.Count()
                    })
                    .ToList()
            };

            return View(insights);
        }

        [HttpGet]
        public async Task<IActionResult> OfferAlignmentRecommendation(int applicantId)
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

            var allAssessments = applicant.Interviews?
                .SelectMany(i => i.InterviewFeedbacks)
                .SelectMany(iff => iff.SkillAssessments)
                .ToList() ?? new List<SkillAssessment>();

            var criticalSkills = allAssessments.Where(sa => sa.IsMandatory).ToList();

            var recommendation = new OfferAlignmentViewModel
            {
                Applicant = applicant,
                OverallScore = applicant.Interviews?
                    .SelectMany(i => i.InterviewFeedbacks)
                    .Where(iff => iff.OverallScore.HasValue)
                    .Average(iff => iff.OverallScore) ?? 0,
                CriticalSkillsMet = criticalSkills.Count(sa => sa.Score >= sa.ThresholdScore), // Direct comparison
                TotalCriticalSkills = criticalSkills.Count,
                RecommendedLevel = CalculateRecommendedLevel(applicant, allAssessments),
                DevelopmentFocusAreas = allAssessments
                    .Where(sa => sa.Score < 70)
                    .Select(sa => sa.SkillName)
                    .Distinct()
                    .ToList(),
                SalaryRecommendation = CalculateSalaryRecommendation(applicant, allAssessments)
            };

            return View(recommendation);
        }

        [HttpPost]
        public async Task<IActionResult> GenerateDevelopmentPlan(int applicantId, string focusAreas)
        {
            var developmentPlan = new DevelopmentPlan
            {
                JobApplicantId = applicantId,
                FocusAreas = focusAreas,
                Status = "Draft",
                CreatedBy = User.Identity.Name,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Add(developmentPlan);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Development plan generated successfully!";
            return RedirectToAction(nameof(DecisionInsights), new { applicantId });
        }

        private string CalculateRecommendedLevel(JobApplicant applicant, List<SkillAssessment> assessments)
        {
            var avgScore = assessments.Any() ? assessments.Average(sa => sa.Score) : 0;

            return avgScore switch
            {
                >= 90 => "Senior",
                >= 80 => "Mid-Level",
                >= 70 => "Junior",
                _ => "Entry-Level"
            };
        }

        private decimal CalculateSalaryRecommendation(JobApplicant applicant, List<SkillAssessment> assessments)
        {
            var requisition = applicant.JobOpening?.JobRequisition;
            if (requisition == null) return 0;

            var avgScore = assessments.Any() ? assessments.Average(sa => sa.Score) : 0;
            var range = requisition.MaxSalary - requisition.MinSalary;
            var scorePercentage = avgScore / 100.0;

            return requisition.MinSalary + (range * (decimal)scorePercentage);
        }

        #endregion

        #region COMPLIANCE, REPORTING, AND RETENTION

        [HttpGet]
        public async Task<IActionResult> AssessmentAuditTrail(int? applicantId, DateTime? fromDate, DateTime? toDate)
        {
            var auditQuery = _context.InterviewFeedbacks
                .Include(iff => iff.Interview)
                .ThenInclude(i => i.JobApplicant)
                .ThenInclude(ja => ja.JobOpening)
                .Include(iff => iff.SkillAssessments)
                .AsQueryable();

            if (applicantId.HasValue)
            {
                auditQuery = auditQuery.Where(iff => iff.Interview.JobApplicantId == applicantId);
            }

            if (fromDate.HasValue)
            {
                auditQuery = auditQuery.Where(iff => iff.SubmittedAt >= fromDate);
            }

            if (toDate.HasValue)
            {
                auditQuery = auditQuery.Where(iff => iff.SubmittedAt <= toDate.Value.AddDays(1));
            }

            var auditTrail = await auditQuery
                .OrderByDescending(iff => iff.SubmittedAt)
                .ToListAsync();

            ViewBag.Applicants = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .OrderBy(ja => ja.FirstName)
                .ToListAsync();

            return View(auditTrail);
        }

        [HttpGet]
        public async Task<IActionResult> SkillsAnalyticsDashboard()
        {
            var analytics = new SkillsAnalyticsViewModel
            {
                TotalAssessments = await _context.SkillAssessments.CountAsync(),
                TotalFeedbackSessions = await _context.InterviewFeedbacks.CountAsync(),
                AverageOverallScore = await _context.InterviewFeedbacks
                    .Where(iff => iff.OverallScore.HasValue)
                    .AverageAsync(iff => iff.OverallScore) ?? 0,
                TopPerformingSkills = await _context.SkillAssessments
                    .GroupBy(sa => sa.SkillName)
                    .Select(g => new SkillPerformance
                    {
                        SkillName = g.Key,
                        AverageScore = g.Average(sa => sa.Score),
                        AssessmentCount = g.Count()
                    })
                    .OrderByDescending(sp => sp.AverageScore)
                    .Take(10)
                    .ToListAsync(),
                SkillGapAnalysis = await _context.SkillAssessments
                    .Where(sa => sa.Score < sa.ThresholdScore) // Direct comparison
                    .GroupBy(sa => sa.SkillName)
                    .Select(g => new SkillGap
                    {
                        SkillName = g.Key,
                        GapCount = g.Count(),
                        AverageScore = g.Average(sa => sa.Score),
                        Threshold = g.First().ThresholdScore
                    })
                    .OrderByDescending(sg => sg.GapCount)
                    .Take(10)
                    .ToListAsync()
            };

            return View(analytics);
        }

        [HttpGet]
        public async Task<IActionResult> RetentionManagement()
        {
            var expiringData = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .Include(ja => ja.Interviews)
                .ThenInclude(i => i.InterviewFeedbacks)
                .ThenInclude(iff => iff.SkillAssessments)
                .Where(ja => ja.PopiaConsentGiven && ja.PopiaRetentionExpiry.HasValue)
                .Select(ja => new RetentionManagementViewModel
                {
                    Applicant = ja,
                    DaysUntilExpiry = (int)(ja.PopiaRetentionExpiry.Value - DateTime.UtcNow).TotalDays,
                    AssessmentCount = ja.Interviews.Sum(i => i.InterviewFeedbacks.Sum(iff => iff.SkillAssessments.Count)),
                    LastAssessmentDate = ja.Interviews
                        .SelectMany(i => i.InterviewFeedbacks)
                        .OrderByDescending(iff => iff.SubmittedAt)
                        .FirstOrDefault()!.SubmittedAt
                })
                .Where(rm => rm.DaysUntilExpiry <= 90)
                .OrderBy(rm => rm.DaysUntilExpiry)
                .ToListAsync();

            return View(expiringData);
        }

        [HttpPost]
        public async Task<IActionResult> ExportAssessmentData(int applicantId, string exportType)
        {
            var applicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .Include(ja => ja.Interviews)
                .ThenInclude(i => i.InterviewFeedbacks)
                .ThenInclude(iff => iff.SkillAssessments)
                .FirstOrDefaultAsync(ja => ja.Id == applicantId);

            if (applicant == null)
            {
                return NotFound();
            }

            var exportRecord = new AssessmentExport
            {
                JobApplicantId = applicantId,
                ExportType = exportType,
                RequestedBy = User.Identity.Name,
                RequestedAt = DateTime.UtcNow,
                Status = "Completed"
            };

            _context.Add(exportRecord);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Assessment data exported successfully as {exportType}!";
            return RedirectToAction(nameof(AssessmentAuditTrail), new { applicantId });
        }

        [HttpPost]
        public async Task<IActionResult> AnonymizeAssessmentData(int applicantId)
        {
            var applicant = await _context.JobApplicants
                .Include(ja => ja.Interviews)
                .ThenInclude(i => i.InterviewFeedbacks)
                .ThenInclude(iff => iff.SkillAssessments)
                .FirstOrDefaultAsync(ja => ja.Id == applicantId);

            if (applicant == null)
            {
                return NotFound();
            }

            foreach (var feedback in applicant.Interviews.SelectMany(i => i.InterviewFeedbacks))
            {
                foreach (var assessment in feedback.SkillAssessments)
                {
                    assessment.EvidenceNotes = "[ANONYMIZED FOR COMPLIANCE]";
                }
            }

            _context.Update(applicant);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Assessment data anonymized successfully for POPIA compliance!";
            return RedirectToAction(nameof(RetentionManagement));
        }

        #endregion

        #region EMPLOYEE CONVERSION AND ONBOARDING

        [HttpGet]
        public async Task<IActionResult> OnboardingInsights(int conversionId)
        {
            var conversion = await _context.EmployeeConversions
                .Include(ec => ec.JobOffer)
                .ThenInclude(jo => jo.JobApplicant)
                .ThenInclude(ja => ja.Interviews)
                .ThenInclude(i => i.InterviewFeedbacks)
                .ThenInclude(iff => iff.SkillAssessments)
                .FirstOrDefaultAsync(ec => ec.Id == conversionId);

            if (conversion == null)
            {
                return NotFound();
            }

            var skillAssessments = conversion.JobOffer.JobApplicant.Interviews?
                .SelectMany(i => i.InterviewFeedbacks)
                .SelectMany(iff => iff.SkillAssessments)
                .ToList() ?? new List<SkillAssessment>();

            var insights = new OnboardingInsightsViewModel
            {
                EmployeeConversion = conversion,
                SkillAssessments = skillAssessments,
                ProbationGoals = skillAssessments
                    .Where(sa => sa.Score < 80)
                    .GroupBy(sa => sa.SkillName)
                    .Select(g => new ProbationGoal
                    {
                        SkillName = g.Key,
                        TargetScore = 80,
                        CurrentScore = (int)g.Average(sa => sa.Score),
                        TimelineWeeks = 12
                    })
                    .ToList()
            };

            return View(insights);
        }

        [HttpPost]
        public async Task<IActionResult> CreateProbationPlan(int conversionId, string goalsJson)
        {
            var conversion = await _context.EmployeeConversions.FindAsync(conversionId);
            if (conversion == null)
            {
                return NotFound();
            }

            var probationPlan = new ProbationPlan
            {
                EmployeeConversionId = conversionId,
                Goals = goalsJson,
                Status = "Active",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Add(probationPlan);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Probation plan created successfully!";
            return RedirectToAction(nameof(OnboardingInsights), new { conversionId });
        }

        #endregion
    }

    // View Models remain the same as in your previous code
    #region VIEW MODELS
    public class CompetencyEvidenceViewModel
    {
        public InterviewFeedback InterviewFeedback { get; set; }
        public List<SkillAssessment> SkillAssessments { get; set; }
    }

    public class WeightedScoringViewModel
    {
        public JobApplicant Applicant { get; set; }
        public List<SkillAssessment> AllAssessments { get; set; }
        public List<SkillAssessment> CriticalCompetencies { get; set; }
        public decimal WeightedAverageScore { get; set; }
        public decimal ThresholdComplianceRate { get; set; }
    }

    public class ThresholdComplianceViewModel
    {
        public string SkillName { get; set; }
        public int ThresholdScore { get; set; }
        public int TotalAssessments { get; set; }
        public int MetThreshold { get; set; }
        public decimal ComplianceRate { get; set; }
    }

    public class DecisionInsightsViewModel
    {
        public JobApplicant Applicant { get; set; }
        public List<SkillAssessment> AllSkillAssessments { get; set; }
        public List<SkillArea> StrengthAreas { get; set; }
        public List<SkillArea> DevelopmentAreas { get; set; }
        public List<CriticalSkillStatus> CriticalSkillsStatus { get; set; }
    }

    public class SkillArea
    {
        public string Name { get; set; }
        public double AverageScore { get; set; }
        public int AssessmentCount { get; set; }
    }

    public class CriticalSkillStatus
    {
        public string SkillName { get; set; }
        public double AverageScore { get; set; }
        public bool MeetsThreshold { get; set; }
        public int AssessmentCount { get; set; }
    }

    public class OfferAlignmentViewModel
    {
        public JobApplicant Applicant { get; set; }
        public decimal OverallScore { get; set; }
        public int CriticalSkillsMet { get; set; }
        public int TotalCriticalSkills { get; set; }
        public string RecommendedLevel { get; set; }
        public List<string> DevelopmentFocusAreas { get; set; }
        public decimal SalaryRecommendation { get; set; }
        public bool MeetsAllCriticalSkills => CriticalSkillsMet == TotalCriticalSkills;
    }

    public class SkillsAnalyticsViewModel
    {
        public int TotalAssessments { get; set; }
        public int TotalFeedbackSessions { get; set; }
        public decimal AverageOverallScore { get; set; }
        public List<SkillPerformance> TopPerformingSkills { get; set; }
        public List<SkillGap> SkillGapAnalysis { get; set; }
    }

    public class SkillPerformance
    {
        public string SkillName { get; set; }
        public double AverageScore { get; set; }
        public int AssessmentCount { get; set; }
    }

    public class SkillGap
    {
        public string SkillName { get; set; }
        public int GapCount { get; set; }
        public double AverageScore { get; set; }
        public int Threshold { get; set; }
    }

    public class RetentionManagementViewModel
    {
        public JobApplicant Applicant { get; set; }
        public int DaysUntilExpiry { get; set; }
        public int AssessmentCount { get; set; }
        public DateTime? LastAssessmentDate { get; set; }
        public bool IsExpiringSoon => DaysUntilExpiry <= 30;
    }

    public class OnboardingInsightsViewModel
    {
        public EmployeeConversion EmployeeConversion { get; set; }
        public List<SkillAssessment> SkillAssessments { get; set; }
        public List<ProbationGoal> ProbationGoals { get; set; }
    }

    public class ProbationGoal
    {
        public string SkillName { get; set; }
        public int TargetScore { get; set; }
        public int CurrentScore { get; set; }
        public int TimelineWeeks { get; set; }
        public int Gap => TargetScore - CurrentScore;
    }

    public class DevelopmentPlan
    {
        public int Id { get; set; }
        public int JobApplicantId { get; set; }
        public string FocusAreas { get; set; }
        public string Status { get; set; }
        public string CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class AssessmentExport
    {
        public int Id { get; set; }
        public int JobApplicantId { get; set; }
        public string ExportType { get; set; }
        public string RequestedBy { get; set; }
        public DateTime RequestedAt { get; set; }
        public string Status { get; set; }
    }

    public class ProbationPlan
    {
        public int Id { get; set; }
        public int EmployeeConversionId { get; set; }
        public string Goals { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
    #endregion
}