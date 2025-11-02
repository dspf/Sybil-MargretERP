using Sybil_MargretERP.Controllers.ATS.Offer_Readiness;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sybil_MargretERP.Models.ATS.Candidate_Pipeline
{
    #region Candidate Pipeline Models
    public class StaffingPlan
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(255)]
        public string Title { get; set; }

        public int FiscalYear { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Draft";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual ICollection<StaffingPlanDetail> StaffingPlanDetails { get; set; }
    }

    // Models/StaffingPlanDetail.cs
    public class StaffingPlanDetail
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("StaffingPlan")]
        public int StaffingPlanId { get; set; }

        [StringLength(255)]
        public string Department { get; set; }

        [StringLength(255)]
        public string RoleTitle { get; set; }

        [StringLength(100)]
        public string ExpectedLevel { get; set; }

        public int Quantity { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual StaffingPlan StaffingPlan { get; set; }
        public virtual ICollection<JobRequisition> JobRequisitions { get; set; }
    }

    // Models/JobRequisition.cs
    public class JobRequisition
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("StaffingPlanDetail")]
        public int StaffingPlanDetailId { get; set; }

        [Required]
        [StringLength(255)]
        public string Title { get; set; }

        public string Description { get; set; }

        // JSON storage for remuneration range
        public string RemunerationRange { get; set; }

        // JSON storage for employment equity targets
        public string EmploymentEquityTargets { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Draft";
        public string? Department { get; set; }

        public int CreatedBy { get; set; } // References User table

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual StaffingPlanDetail StaffingPlanDetail { get; set; }
        public virtual ICollection<JobOpening> JobOpenings { get; set; }
        public decimal MinSalary { get; internal set; }
        public decimal MaxSalary { get; internal set; }
        public string? EmploymentType { get; internal set; }
        public string? WorkArrangement { get; internal set; }
    }

    // Models/JobOpening.cs
    public class JobOpening
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("JobRequisition")]
        public int JobRequisitionId { get; set; }

        // JSON storage for source channels
        public string SourceChannels { get; set; }

        public DateTime? PostingStartDate { get; set; }
        public DateTime? PostingEndDate { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Open";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual JobRequisition JobRequisition { get; set; }
        public virtual ICollection<JobApplicant> JobApplicants { get; set; }
        public virtual ICollection<InterviewRound> InterviewRounds { get; set; }
    }

    // Models/JobApplicant.cs
    public class JobApplicant
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("JobOpening")]
        public int JobOpeningId { get; set; }

        [Required]
        [StringLength(100)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; }

        [Required]
        [StringLength(100)]
        public string LastName { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(255)]
        public string Email { get; set; }

        public string ResumeUrl { get; set; }

        public string Phone { get; set; }

        public string PhoneNumber { get; set; }

        public bool PopiaConsentGiven { get; set; } = false;

        public DateTime? PopiaRetentionExpiry { get; set; }

        [StringLength(100)]
        public string Source { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Applied";

        public DateTime AppliedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual JobOpening JobOpening { get; set; }
        public virtual ICollection<Interview> Interviews { get; set; }
        public virtual ICollection<JobOffer> JobOffers { get; set; }
        public string StatusReason { get; internal set; }
        public virtual ICollection<OfferReadinessAudit> OfferReadinessAudits { get; set; }
        public virtual ICollection<CompensationValidationResult> CompensationValidationResults { get; set; }
        public virtual ICollection<CompensationEscalation> CompensationEscalations { get; set; }
    }

    // Models/InterviewRound.cs
    public class InterviewRound
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("JobOpening")]
        public int JobOpeningId { get; set; }

        [Required]
        [StringLength(255)]
        public string Name { get; set; }

        public int Sequence { get; set; }

        public string Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual JobOpening JobOpening { get; set; }
        public virtual ICollection<Interview> Interviews { get; set; }
    }

    // Models/Interview.cs
    public class Interview
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("JobApplicant")]
        public int JobApplicantId { get; set; }

        [ForeignKey("InterviewRound")]
        public int InterviewRoundId { get; set; }

        public DateTime? ScheduledStart { get; set; }
        public DateTime? ScheduledEnd { get; set; }

        [StringLength(100)]
        public string Platform { get; set; }

        public string MeetingUrl { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Scheduled";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual JobApplicant JobApplicant { get; set; }
        public virtual InterviewRound InterviewRound { get; set; }
        public virtual ICollection<InterviewDetail> InterviewDetails { get; set; }
        public virtual ICollection<InterviewFeedback> InterviewFeedbacks { get; set; }
    }

    // Models/InterviewDetail.cs
    public class InterviewDetail
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Interview")]
        public int InterviewId { get; set; }

        public int InterviewerId { get; set; } // References User table

        [StringLength(100)]
        public string InterviewerRole { get; set; }

        public bool ConfirmedAttendance { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual Interview Interview { get; set; }
    }

    // Models/InterviewFeedback.cs
    public class InterviewFeedback
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Interview")]
        public int InterviewId { get; set; }

        public int InterviewerId { get; set; } // References User table

        // JSON storage for competency scores
        public string CompetencyScores { get; set; }

        [Range(1, 5)]
        public decimal? OverallScore { get; set; }

        [StringLength(50)]
        public string Recommendation { get; set; }

        public virtual ApplicationUser SubmittedBy { get; set; }

        public string FeedbackNotes { get; set; }

        // JSON storage for attachment URLs
        public string PopiaAttachmentUrls { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual Interview Interview { get; set; }
        public virtual ICollection<SkillAssessment> SkillAssessments { get; set; }
    }

    // Models/SkillAssessment.cs
    public class SkillAssessment
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("InterviewFeedback")]
        public int InterviewFeedbackId { get; set; }

        [Required]
        [StringLength(255)]
        public string SkillName { get; set; }

        [Range(1, 5)]
        public int Score { get; set; }

        [Range(0, 1)]
        public decimal Weight { get; set; }

        public string Notes { get; set; }
        public string SkillCategory { get; set; } 

        public DateTime AssessedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual InterviewFeedback InterviewFeedback { get; set; }
        public bool ThresholdMet { get; internal set; }
        public string EvidenceNotes { get; internal set; }
        public bool IsMandatory { get; internal set; }
        public int ThresholdScore { get; internal set; }
        public string? AssessedBy { get; internal set; }
    }

    // Models/JobOffer.cs
    public class JobOffer
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("JobApplicant")]
        public int JobApplicantId { get; set; }

        // JSON storage for offer details
        public string OfferDetails { get; set; }

        // JSON storage for approval lineage
        public string ApprovalLineage { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Draft";

        public string DigitalSignatureUrl { get; set; }

        public string VisaRequirements { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual JobApplicant JobApplicant { get; set; }
        public virtual EmployeeConversion EmployeeConversion { get; set; }
        public double? SalaryAmount { get; internal set; }
        public string? CurrencyCode { get; internal set; }
        public int? AnnualCTC { get; internal set; }
        public string EmploymentType { get; internal set; }
        public string WorkArrangement { get; internal set; }
        public string? PreparedBy { get; internal set; }
        public string? ApprovedBy { get; internal set; }
        public DateTime? ApprovedAt { get; internal set; }
        public DateTime? OfferSentAt { get; internal set; }
        public DateTime? AcceptanceTimestamp { get; internal set; }
        public string? DigitalSignatureReference { get; internal set; }
        public string? VisaStatus { get; internal set; }
        public string? MedicalClearanceStatus { get; internal set; }
        public string? BackgroundCheckStatus { get; internal set; }

        public virtual ICollection<OfferApproval> OfferApprovals { get; set; }
        public virtual ICollection<OfferDistribution> OfferDistributions { get; set; }
        public virtual ICollection<OfferResponse> OfferResponses { get; set; }
        public virtual ICollection<OfferComplianceUpdate> OfferComplianceUpdates { get; set; }
    }

    // Models/EmployeeConversion.cs
    public class EmployeeConversion
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("JobOffer")]
        public int JobOfferId { get; set; }

        public int? EmployeeId { get; set; } // References HRMS employee record

        [StringLength(50)]
        public string ConversionStatus { get; set; } = "Pending";

        [StringLength(50)]
        public string PayrollSetupStatus { get; set; }

        [StringLength(50)]
        public string SarsUifStatus { get; set; }

        public DateTime? ConvertedAt { get; set; }

        public string Notes { get; set; }

        // Navigation properties
        public virtual JobOffer JobOffer { get; set; }
        public DateTime CreatedAt { get; internal set; }
    }

    #endregion
}
