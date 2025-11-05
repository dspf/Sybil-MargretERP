// Controllers/ATSController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Data;
using Sybil_MargretERP.Models;
using Sybil_MargretERP.Models.ATS.Candidate_Pipeline;
using System.Linq;
using System.Threading.Tasks;

namespace Sybil_MargretERP.Controllers
{
    public class ATSController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ATSController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Dashboard()
        {
            var dashboardData = new ATSDashboardViewModel
            {
                TotalOpenJobs = await _context.JobOpenings.CountAsync(jo => jo.Status == "Open"),
                TotalApplicants = await _context.JobApplicants.CountAsync(),
                TotalInterviews = await _context.Interviews.CountAsync(i => i.Status == "Scheduled" || i.Status == "Completed"),
                TotalOffers = await _context.JobOffers.CountAsync(jo => jo.Status == "Sent" || jo.Status == "Accepted"),

                RecentApplicants = await _context.JobApplicants
                    .Include(ja => ja.JobOpening)
                    .OrderByDescending(ja => ja.AppliedAt)
                    .Take(5)
                    .ToListAsync(),

                UpcomingInterviews = await _context.Interviews
                    .Include(i => i.JobApplicant)
                    .Include(i => i.InterviewRound)
                    .Where(i => i.ScheduledStart >= DateTime.Now && i.Status == "Scheduled")
                    .OrderBy(i => i.ScheduledStart)
                    .Take(5)
                    .ToListAsync(),

                PipelineStats = await GetPipelineStats()
            };

            return View(dashboardData);
        }

        public IActionResult Reports()
        {
            return View();
        }

        private async Task<PipelineStats> GetPipelineStats()
        {
            var stats = new PipelineStats
            {
                Applied = await _context.JobApplicants.CountAsync(ja => ja.Status == "Applied"),
                Screening = await _context.JobApplicants.CountAsync(ja => ja.Status == "Screening"),
                Interview = await _context.JobApplicants.CountAsync(ja => ja.Status == "Interview"),
                Offer = await _context.JobApplicants.CountAsync(ja => ja.Status == "Offer"),
                Hired = await _context.JobApplicants.CountAsync(ja => ja.Status == "Hired")
            };

            stats.Total = stats.Applied + stats.Screening + stats.Interview + stats.Offer + stats.Hired;
            return stats;
        }
    }

    public class ATSDashboardViewModel
    {
        public int TotalOpenJobs { get; set; }
        public int TotalApplicants { get; set; }
        public int TotalInterviews { get; set; }
        public int TotalOffers { get; set; }
        public List<JobApplicant> RecentApplicants { get; set; }
        public List<Interview> UpcomingInterviews { get; set; }
        public PipelineStats PipelineStats { get; set; }
    }

    public class PipelineStats
    {
        public int Total { get; set; }
        public int Applied { get; set; }
        public int Screening { get; set; }
        public int Interview { get; set; }
        public int Offer { get; set; }
        public int Hired { get; set; }
    }
}