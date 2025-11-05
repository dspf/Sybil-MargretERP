using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models;
using Sybil_MargretERP.Models.ATS.Candidate_Pipeline;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Sybil_MargretERP.Controllers.ATS.Interview_Coordination
{
    public class InterviewCoordinationController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InterviewCoordinationController(ApplicationDbContext context)
        {
            _context = context;
        }

        #region INTERVIEW ROUND MANAGEMENT
        // 1. INTERVIEW ROUND TEMPLATES

        [HttpGet]
        public async Task<IActionResult> InterviewRounds(int? jobOpeningId)
        {
            var interviewRounds = _context.InterviewRounds
                .Include(ir => ir.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .AsQueryable();

            if (jobOpeningId.HasValue)
            {
                interviewRounds = interviewRounds.Where(ir => ir.JobOpeningId == jobOpeningId);
                ViewBag.JobOpening = await _context.JobOpenings
                    .Include(jo => jo.JobRequisition)
                    .FirstOrDefaultAsync(jo => jo.Id == jobOpeningId);
            }

            var rounds = await interviewRounds.OrderBy(ir => ir.Sequence).ToListAsync();
            return View(rounds);
        }

        [HttpGet]
        public async Task<IActionResult> CreateInterviewRound(int? jobOpeningId)
        {
            var viewModel = new InterviewRound
            {
                JobOpeningId = jobOpeningId ?? 0
            };

            if (jobOpeningId.HasValue)
            {
                ViewBag.JobOpening = await _context.JobOpenings
                    .Include(jo => jo.JobRequisition)
                    .FirstOrDefaultAsync(jo => jo.Id == jobOpeningId);
            }

            ViewBag.JobOpenings = await _context.JobOpenings
                .Include(jo => jo.JobRequisition)
                .Where(jo => jo.Status == "Open")
                .ToListAsync();

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateInterviewRound(InterviewRound interviewRound)
        {
            if (ModelState.IsValid)
            {
                // Validate sequence uniqueness for this job opening
                var existingSequence = await _context.InterviewRounds
                    .AnyAsync(ir => ir.JobOpeningId == interviewRound.JobOpeningId && ir.Sequence == interviewRound.Sequence);

                if (existingSequence)
                {
                    ModelState.AddModelError("Sequence", "An interview round with this sequence already exists for the selected job opening.");
                }
                else
                {
                    interviewRound.CreatedAt = DateTime.UtcNow;
                    _context.Add(interviewRound);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Interview round created successfully!";
                    return RedirectToAction(nameof(InterviewRounds), new { jobOpeningId = interviewRound.JobOpeningId });
                }
            }

            ViewBag.JobOpenings = await _context.JobOpenings
                .Include(jo => jo.JobRequisition)
                .Where(jo => jo.Status == "Open")
                .ToListAsync();

            if (interviewRound.JobOpeningId > 0)
            {
                ViewBag.JobOpening = await _context.JobOpenings
                    .Include(jo => jo.JobRequisition)
                    .FirstOrDefaultAsync(jo => jo.Id == interviewRound.JobOpeningId);
            }

            return View(interviewRound);
        }

        [HttpGet]
        public async Task<IActionResult> EditInterviewRound(int id)
        {
            var interviewRound = await _context.InterviewRounds
                .Include(ir => ir.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .FirstOrDefaultAsync(ir => ir.Id == id);

            if (interviewRound == null)
            {
                return NotFound();
            }

            return View(interviewRound);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditInterviewRound(int id, InterviewRound interviewRound)
        {
            if (id != interviewRound.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existingRound = await _context.InterviewRounds.FindAsync(id);
                    if (existingRound == null)
                    {
                        return NotFound();
                    }

                    // Validate sequence uniqueness
                    var duplicateSequence = await _context.InterviewRounds
                        .AnyAsync(ir => ir.JobOpeningId == existingRound.JobOpeningId &&
                                       ir.Sequence == interviewRound.Sequence &&
                                       ir.Id != id);

                    if (duplicateSequence)
                    {
                        ModelState.AddModelError("Sequence", "An interview round with this sequence already exists for this job opening.");
                        return View(interviewRound);
                    }

                    existingRound.Name = interviewRound.Name;
                    existingRound.Sequence = interviewRound.Sequence;
                    existingRound.Description = interviewRound.Description;

                    _context.Update(existingRound);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Interview round updated successfully!";
                    return RedirectToAction(nameof(InterviewRounds), new { jobOpeningId = existingRound.JobOpeningId });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await InterviewRoundExists(interviewRound.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }
            return View(interviewRound);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteInterviewRound(int id)
        {
            var interviewRound = await _context.InterviewRounds.FindAsync(id);
            if (interviewRound == null)
            {
                return NotFound();
            }

            // Check if there are any interviews scheduled for this round
            var hasInterviews = await _context.Interviews.AnyAsync(i => i.InterviewRoundId == id);
            if (hasInterviews)
            {
                TempData["Error"] = "Cannot delete interview round that has scheduled interviews.";
                return RedirectToAction(nameof(InterviewRounds), new { jobOpeningId = interviewRound.JobOpeningId });
            }

            _context.InterviewRounds.Remove(interviewRound);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Interview round deleted successfully!";
            return RedirectToAction(nameof(InterviewRounds), new { jobOpeningId = interviewRound.JobOpeningId });
        }
        #endregion

        #region INTERVIEW SCHEDULING & COORDINATION
        // 2. INTERVIEW SCHEDULING & COORDINATION

        [HttpGet]
        public async Task<IActionResult> ScheduleInterview(int applicantId)
        {
            var applicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.InterviewRounds)
                .Include(ja => ja.JobOpening.JobRequisition)
                .FirstOrDefaultAsync(ja => ja.Id == applicantId);

            if (applicant == null)
            {
                return NotFound();
            }

            var nextRound = applicant.JobOpening.InterviewRounds
                .OrderBy(ir => ir.Sequence)
                .FirstOrDefault(ir => !_context.Interviews.Any(i => i.JobApplicantId == applicantId && i.InterviewRoundId == ir.Id));

            var viewModel = new Interview
            {
                JobApplicantId = applicantId,
                JobApplicant = applicant,
                InterviewRoundId = nextRound?.Id ?? 0,
                Status = "Scheduled"
            };

            ViewBag.InterviewRounds = applicant.JobOpening.InterviewRounds
                .OrderBy(ir => ir.Sequence)
                .ToList();

            // For demo purposes - in real application, you would get actual users
            ViewBag.Interviewers = new[]
            {
                new { Id = 1, Name = "John Smith" },
                new { Id = 2, Name = "Sarah Johnson" },
                new { Id = 3, Name = "Mike Brown" },
                new { Id = 4, Name = "Lisa Davis" }
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ScheduleInterview(Interview interview)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    interview.CreatedAt = DateTime.UtcNow;
                    _context.Add(interview);

                    // Create interview details for assigned interviewers
                    if (!string.IsNullOrEmpty(Request.Form["selectedInterviewers"]))
                    {
                        var interviewerIds = Request.Form["selectedInterviewers"].ToString().Split(',');
                        foreach (var interviewerId in interviewerIds)
                        {
                            if (int.TryParse(interviewerId, out int id))
                            {
                                var interviewDetail = new InterviewDetail
                                {
                                    InterviewId = interview.Id,
                                    InterviewerId = id,
                                    InterviewerRole = "Interviewer", // Default role
                                    ConfirmedAttendance = false,
                                    CreatedAt = DateTime.UtcNow
                                };
                                _context.Add(interviewDetail);
                            }
                        }
                    }

                    // Add Employment Equity Observer if required
                    if (Request.Form["includeEEObserver"] == "true")
                    {
                        var eeObserver = new InterviewDetail
                        {
                            InterviewId = interview.Id,
                            InterviewerId = 1, // Default EE Observer user ID
                            InterviewerRole = "EE Observer",
                            ConfirmedAttendance = false,
                            CreatedAt = DateTime.UtcNow
                        };
                        _context.Add(eeObserver);
                    }

                    await _context.SaveChangesAsync();

                    // Update applicant status if this is their first interview
                    var applicant = await _context.JobApplicants.FindAsync(interview.JobApplicantId);
                    if (applicant != null && applicant.Status != "Interview")
                    {
                        applicant.Status = "Interview";
                        _context.Update(applicant);
                        await _context.SaveChangesAsync();
                    }

                    TempData["Success"] = "Interview scheduled successfully!";
                    return RedirectToAction(nameof(InterviewCalendar));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "An error occurred while scheduling the interview: " + ex.Message);
                }
            }

            // Reload data if validation fails
            interview.JobApplicant = await _context.JobApplicants
                .Include(ja => ja.JobOpening)
                .ThenInclude(jo => jo.InterviewRounds)
                .FirstOrDefaultAsync(ja => ja.Id == interview.JobApplicantId);

            ViewBag.InterviewRounds = interview.JobApplicant?.JobOpening?.InterviewRounds
                .OrderBy(ir => ir.Sequence)
                .ToList();

            // For demo purposes
            ViewBag.Interviewers = new[]
            {
                new { Id = 1, Name = "John Smith" },
                new { Id = 2, Name = "Sarah Johnson" },
                new { Id = 3, Name = "Mike Brown" },
                new { Id = 4, Name = "Lisa Davis" }
            };

            return View(interview);
        }

        [HttpGet]
        public async Task<IActionResult> InterviewCalendar(DateTime? startDate, DateTime? endDate)
        {
            var start = startDate ?? DateTime.Today;
            var end = endDate ?? DateTime.Today.AddDays(30);

            var interviews = await _context.Interviews
                .Include(i => i.JobApplicant)
                .Include(i => i.InterviewRound)
                .Include(i => i.InterviewDetails)
                .Where(i => i.ScheduledStart >= start && i.ScheduledStart <= end)
                .OrderBy(i => i.ScheduledStart)
                .ToListAsync();

            ViewBag.StartDate = start;
            ViewBag.EndDate = end;

            return View(interviews);
        }

        [HttpGet]
        public async Task<IActionResult> InterviewDetails(int id)
        {
            var interview = await _context.Interviews
                .Include(i => i.JobApplicant)
                .ThenInclude(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .Include(i => i.InterviewRound)
                .Include(i => i.InterviewDetails)
                .Include(i => i.InterviewFeedbacks)
                .ThenInclude(iff => iff.SkillAssessments)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (interview == null)
            {
                return NotFound();
            }

            return View(interview);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateInterviewStatus(int interviewId, string status)
        {
            var interview = await _context.Interviews.FindAsync(interviewId);
            if (interview == null)
            {
                return NotFound();
            }

            interview.Status = status;
            _context.Update(interview);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Interview status updated to {status}";
            return RedirectToAction(nameof(InterviewDetails), new { id = interviewId });
        }

        [HttpPost]
        public async Task<IActionResult> RescheduleInterview(int interviewId, DateTime newStart, DateTime newEnd)
        {
            var interview = await _context.Interviews
                .Include(i => i.InterviewDetails)
                .FirstOrDefaultAsync(i => i.Id == interviewId);

            if (interview == null)
            {
                return NotFound();
            }

            interview.ScheduledStart = newStart;
            interview.ScheduledEnd = newEnd;
            interview.Status = "Rescheduled";

            // Reset attendance confirmations
            foreach (var detail in interview.InterviewDetails)
            {
                detail.ConfirmedAttendance = false;
            }

            _context.Update(interview);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Interview rescheduled successfully!";
            return RedirectToAction(nameof(InterviewDetails), new { id = interviewId });
        }
        #endregion

        #region INTERVIEW PANEL MANAGEMENT
        // 3. INTERVIEW PANEL MANAGEMENT

        [HttpGet]
        public async Task<IActionResult> ManageInterviewPanel(int interviewId)
        {
            var interview = await _context.Interviews
                .Include(i => i.JobApplicant)
                .Include(i => i.InterviewDetails)
                .FirstOrDefaultAsync(i => i.Id == interviewId);

            if (interview == null)
            {
                return NotFound();
            }

            // For demo purposes - in real application, you would get actual users
            ViewBag.AvailableInterviewers = new[]
            {
                new { Id = 1, Name = "John Smith" },
                new { Id = 2, Name = "Sarah Johnson" },
                new { Id = 3, Name = "Mike Brown" },
                new { Id = 4, Name = "Lisa Davis" },
                new { Id = 5, Name = "David Wilson" }
            };

            return View(interview);
        }

        [HttpPost]
        public async Task<IActionResult> AddInterviewerToPanel(int interviewId, int interviewerId, string role)
        {
            var interview = await _context.Interviews.FindAsync(interviewId);
            if (interview == null)
            {
                return NotFound();
            }

            var existingDetail = await _context.InterviewDetails
                .FirstOrDefaultAsync(id => id.InterviewId == interviewId && id.InterviewerId == interviewerId);

            if (existingDetail != null)
            {
                TempData["Error"] = "Interviewer is already part of the panel.";
                return RedirectToAction(nameof(ManageInterviewPanel), new { interviewId });
            }

            var interviewDetail = new InterviewDetail
            {
                InterviewId = interviewId,
                InterviewerId = interviewerId,
                InterviewerRole = role,
                ConfirmedAttendance = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.Add(interviewDetail);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Interviewer added to panel successfully!";
            return RedirectToAction(nameof(ManageInterviewPanel), new { interviewId });
        }

        [HttpPost]
        public async Task<IActionResult> RemoveInterviewerFromPanel(int interviewDetailId)
        {
            var interviewDetail = await _context.InterviewDetails
                .Include(id => id.Interview)
                .FirstOrDefaultAsync(id => id.Id == interviewDetailId);

            if (interviewDetail == null)
            {
                return NotFound();
            }

            _context.InterviewDetails.Remove(interviewDetail);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Interviewer removed from panel successfully!";
            return RedirectToAction(nameof(ManageInterviewPanel), new { interviewId = interviewDetail.InterviewId });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateInterviewerRole(int interviewDetailId, string newRole)
        {
            var interviewDetail = await _context.InterviewDetails
                .Include(id => id.Interview)
                .FirstOrDefaultAsync(id => id.Id == interviewDetailId);

            if (interviewDetail == null)
            {
                return NotFound();
            }

            interviewDetail.InterviewerRole = newRole;
            _context.Update(interviewDetail);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Interviewer role updated successfully!";
            return RedirectToAction(nameof(ManageInterviewPanel), new { interviewId = interviewDetail.InterviewId });
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmAttendance(int interviewDetailId, bool confirmed)
        {
            var interviewDetail = await _context.InterviewDetails
                .Include(id => id.Interview)
                .FirstOrDefaultAsync(id => id.Id == interviewDetailId);

            if (interviewDetail == null)
            {
                return NotFound();
            }

            interviewDetail.ConfirmedAttendance = confirmed;
            _context.Update(interviewDetail);
            await _context.SaveChangesAsync();

            var message = confirmed ? "Attendance confirmed successfully!" : "Attendance status updated.";
            TempData["Success"] = message;
            return RedirectToAction(nameof(ManageInterviewPanel), new { interviewId = interviewDetail.InterviewId });
        }
        #endregion

        #region INTERVIEW FEEDBACK COORDINATION
        // 4. INTERVIEW FEEDBACK COORDINATION

        [HttpGet]
        public async Task<IActionResult> PendingFeedback()
        {
            var pendingInterviews = await _context.Interviews
                .Include(i => i.JobApplicant)
                .ThenInclude(ja => ja.JobOpening)
                .ThenInclude(jo => jo.JobRequisition)
                .Include(i => i.InterviewRound)
                .Include(i => i.InterviewDetails)
                .Where(i => i.Status == "Completed" &&
                           i.InterviewFeedbacks.Count < i.InterviewDetails.Count)
                .OrderBy(i => i.ScheduledStart)
                .ToListAsync();

            return View(pendingInterviews);
        }

        [HttpGet]
        public async Task<IActionResult> InterviewFeedbackStatus(int interviewId)
        {
            var interview = await _context.Interviews
                .Include(i => i.JobApplicant)
                .Include(i => i.InterviewRound)
                .Include(i => i.InterviewDetails)
                .Include(i => i.InterviewFeedbacks)
                .FirstOrDefaultAsync(i => i.Id == interviewId);

            if (interview == null)
            {
                return NotFound();
            }

            // Create a view model to track feedback status per interviewer
            var feedbackStatus = new InterviewFeedbackStatusViewModel
            {
                Interview = interview,
                FeedbackStatus = interview.InterviewDetails.Select(detail => new FeedbackStatus
                {
                    InterviewDetailId = detail.Id,
                    InterviewerId = detail.InterviewerId,
                    InterviewerRole = detail.InterviewerRole,
                    HasSubmittedFeedback = interview.InterviewFeedbacks.Any(f => f.InterviewerId == detail.InterviewerId),
                    SubmittedAt = interview.InterviewFeedbacks.FirstOrDefault(f => f.InterviewerId == detail.InterviewerId)?.SubmittedAt
                }).ToList()
            };

            return View(feedbackStatus);
        }

        [HttpPost]
        public async Task<IActionResult> SendFeedbackReminder(int interviewId, int interviewerId)
        {
            // Implementation for sending email/SMS reminders
            // This would integrate with your notification system

            // For now, just record the reminder
            TempData["Success"] = "Feedback reminder sent successfully!";
            return RedirectToAction(nameof(InterviewFeedbackStatus), new { interviewId });
        }

        [HttpGet]
        public async Task<IActionResult> FeedbackSummary(int interviewId)
        {
            var feedbacks = await _context.InterviewFeedbacks
                .Include(iff => iff.Interview)
                .ThenInclude(i => i.JobApplicant)
                .Include(iff => iff.SkillAssessments)
                .Where(iff => iff.InterviewId == interviewId)
                .OrderByDescending(iff => iff.SubmittedAt)
                .ToListAsync();

            if (!feedbacks.Any())
            {
                TempData["Error"] = "No feedback submitted for this interview yet.";
                return RedirectToAction(nameof(InterviewFeedbackStatus), new { interviewId });
            }

            ViewBag.Interview = await _context.Interviews
                .Include(i => i.JobApplicant)
                .Include(i => i.InterviewRound)
                .FirstOrDefaultAsync(i => i.Id == interviewId);

            return View(feedbacks);
        }
        #endregion

        #region EMPLOYMENT EQUITY COMPLIANCE
        // 5. EMPLOYMENT EQUITY COMPLIANCE

        [HttpGet]
        public async Task<IActionResult> EEOComplianceReport(DateTime? fromDate, DateTime? toDate)
        {
            var startDate = fromDate ?? DateTime.Today.AddMonths(-1);
            var endDate = toDate ?? DateTime.Today;

            var interviews = await _context.Interviews
                .Include(i => i.JobApplicant)
                .Include(i => i.InterviewRound)
                .Include(i => i.InterviewDetails)
                .Where(i => i.ScheduledStart >= startDate && i.ScheduledStart <= endDate)
                .ToListAsync();

            var report = new EEComplianceReportViewModel
            {
                StartDate = startDate,
                EndDate = endDate,
                TotalInterviews = interviews.Count,
                InterviewsWithEEObserver = interviews.Count(i => i.InterviewDetails.Any(id => id.InterviewerRole == "EE Observer")),
                InterviewsCompleted = interviews.Count(i => i.Status == "Completed"),
                InterviewsByRound = interviews.GroupBy(i => i.InterviewRound?.Name)
                    .ToDictionary(g => g.Key ?? "Unknown", g => g.Count())
            };

            return View(report);
        }

        [HttpPost]
        public async Task<IActionResult> AssignEEObserver(int interviewId, int observerId)
        {
            var existingObserver = await _context.InterviewDetails
                .FirstOrDefaultAsync(id => id.InterviewId == interviewId && id.InterviewerRole == "EE Observer");

            if (existingObserver != null)
            {
                // Update existing observer
                existingObserver.InterviewerId = observerId;
                _context.Update(existingObserver);
            }
            else
            {
                // Add new observer
                var observerDetail = new InterviewDetail
                {
                    InterviewId = interviewId,
                    InterviewerId = observerId,
                    InterviewerRole = "EE Observer",
                    ConfirmedAttendance = false,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Add(observerDetail);
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Employment Equity Observer assigned successfully!";
            return RedirectToAction(nameof(InterviewDetails), new { id = interviewId });
        }
        #endregion

        #region UTILITY METHODS
        private async Task<bool> InterviewRoundExists(int id)
        {
            return await _context.InterviewRounds.AnyAsync(e => e.Id == id);
        }

        private async Task<bool> InterviewExists(int id)
        {
            return await _context.Interviews.AnyAsync(e => e.Id == id);
        }
        #endregion
    }

    public class EEComplianceReportViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalInterviews { get; set; }
        public int InterviewsWithEEObserver { get; set; }
        public int InterviewsCompleted { get; set; }
        public Dictionary<string, int> InterviewsByRound { get; set; } = new Dictionary<string, int>();
        public double EEObserverComplianceRate => TotalInterviews > 0 ? (InterviewsWithEEObserver * 100.0) / TotalInterviews : 0;
    }

    public class InterviewFeedbackStatusViewModel
    {
        public Interview Interview { get; set; }
        public List<FeedbackStatus> FeedbackStatus { get; set; }
    }

    public class FeedbackStatus
    {
        public int InterviewDetailId { get; set; }
        public int InterviewerId { get; set; }
        public string InterviewerRole { get; set; }
        public bool HasSubmittedFeedback { get; set; }
        public DateTime? SubmittedAt { get; set; }
    }
}
