using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sybil_MargretERP.Models.HRMS
{
    #region Exit Management Models
    public class Grievance
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid EmployeeId { get; set; }

        [Required]
        public Guid GrievanceCategoryId { get; set; }

        public GrievanceType GrievanceType { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; }

        [Required]
        public string Description { get; set; }

        public Priority Priority { get; set; }
        public GrievanceStatus Status { get; set; }

        [Required]
        public Guid AssignedToEmployeeId { get; set; }

        public short EscalationLevel { get; set; } = 0;
        public bool IsConfidential { get; set; } = false;

        [DataType(DataType.Date)]
        public DateTime? SlaDueDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? SlaBreachDate { get; set; }

        public string ResolutionDetails { get; set; }

        // Explicit foreign key for ResolutionBy
        public Guid? ResolutionByEmployeeId { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ResolutionDate { get; set; }

        public string ActionTaken { get; set; }
        public string RecurrencePrevention { get; set; }

        public Guid[] Attachments { get; set; }

        // Navigation properties with explicit foreign keys
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [ForeignKey("GrievanceCategoryId")]
        public virtual GrievanceCategory GrievanceCategory { get; set; }

        [ForeignKey("AssignedToEmployeeId")]
        public virtual Employee AssignedToEmployee { get; set; }

        [ForeignKey("ResolutionByEmployeeId")]
        public virtual Employee ResolutionByEmployee { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }

    public class GrievanceCategory
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string ResolutionSlaDays { get; set; }
        public bool IsActive { get; set; }

        // Navigation
        public ICollection<Grievance> Grievances { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public class EmployeeResignation
    {
        public Guid Id { get; set; }
        public Guid EmployeeId { get; set; }
        public Guid ResignationTypeId { get; set; }
        public DateTime ResignationDate { get; set; }
        public DateTime LastWorkingDay { get; set; }
        public short NoticePeriodRequired { get; set; }
        public bool NoticePeriodWaived { get; set; }
        public bool IsRehirable { get; set; }
        public string? Reason { get; set; }
        public decimal? BuyoutAmount { get; set; }
        public bool CounterOfferMade { get; set; }
        public string CounterOfferDetails { get; set; }
        public bool? CounterOfferAccepted { get; set; }
        public DateTime? WithdrawalDate { get; set; }
        public ClearanceStatus ClearanceStatus { get; set; }
        public bool ExitInterviewCompleted { get; set; }
        public RehireEligibility RehireEligibility { get; set; }
        public string RehireNotes { get; set; }

        // Navigation
        public Employee Employee { get; set; }
        public ResignationType ResignationType { get; set; }
        public ICollection<ExitInterview> ExitInterviews { get; set; }
        public ICollection<FnfCalculation> FnfCalculations { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public class ResignationType
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }

        // Navigation
        public ICollection<EmployeeResignation> EmployeeResignations { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public class ExitInterview
    {
        public Guid Id { get; set; }
        public Guid EmployeeId { get; set; }
        public Guid InterviewerId { get; set; }
        public Guid ResignationId { get; set; }
        public Guid QuestionnaireTemplateId { get; set; }
        public DateTime ConductedDate { get; set; }
        public DateTime InterviewDate { get; set; }
        public ExitReason ReasonForLeavingPrimary { get; set; }
        public ExitReason? ReasonForLeavingSecondary { get; set; }
        public short SatisfactionRating { get; set; }
        public bool WouldRecommendCompany { get; set; }
        public bool WouldReturn { get; set; }
        public string ImprovementSuggestions { get; set; }
        public string OverallFeedback { get; set; }
        public string Responses { get; set; } // JSON

        // Navigation
        public Employee Employee { get; set; }
        public Employee Interviewer { get; set; }
        public EmployeeResignation Resignation { get; set; }
        public QuestionnaireTemplate QuestionnaireTemplate { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public class QuestionnaireTemplate
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Questions { get; set; } // JSON
        public bool IsActive { get; set; }

        // Navigation
        public ICollection<ExitInterview> ExitInterviews { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public enum PaymentStatus 
    { 
        Pending, 
        Processed, 
        Failed, 
        Cancelled 
    }


    public class FnfCalculation
    {
        public Guid Id { get; set; }
        public Guid ResignationId { get; set; }
        public DateTime CalculationDate { get; set; }
        public string? Status { get; set; }
        public decimal BonusProrated { get; set; }
        public decimal? RetrenchmentBenefits { get; set; }
        public decimal Deductions { get; set; }
        public decimal LoansOutstanding { get; set; }
        public decimal AdvanceRecovery { get; set; }
        public decimal OtherAdjustments { get; set; }
        public decimal NetPayable { get; set; }
        public DateTime? PaymentDate { get; set; }
        public string PaymentReference { get; set; }
        public PaymentMode PaymentMode { get; set; }
        public Guid? BankDetailsId { get; set; }
        public PaymentStatus paymentStatus { get; set; }
        public string CalculationDetails { get; set; } // JSON

        // Navigation
        public EmployeeResignation Resignation { get; set; }
        public EmployeeBankDetail BankDetails { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
        public decimal LoanRecovery { get; set; }
        public decimal OtherDeductions { get; set; }
        public decimal? NoticePay { get; set; }
        public decimal? LeaveEncashment { get; set; }
        public decimal? Gratuity { get; set; }
        public decimal? OtherDues { get; set; }
        public decimal? TaxDeducted { get; set; }
    }

    public enum GrievanceType
    {
        Harassment,
        Discrimination,
        Performance,
        Compensation,
        WorkingConditions,
        Other
    }

    public enum Priority
    {
        Low,
        Medium,
        High,
        Critical
    }

    public enum GrievanceStatus
    {
        Logged,
        InReview,
        Resolved,
        Closed,
        Escalated
    }

    public enum ClearanceStatus
    {
        Pending,
        InProgress,
        Completed,
        OnHold
    }

    public enum RehireEligibility
    {
        Eligible,
        NotEligible,
        Conditional
    }

    public enum ExitReason
    {
        BetterOpportunity,
        CareerChange,
        Compensation,
        WorkLifeBalance,
        Management,
        WorkEnvironment,
        PersonalReasons,
        Health,
        Retirement,
        Other
    }

    public enum PaymentMode
    {
        EFT,
        Cheque,
        Cash,
        Other
    }
    #endregion
}
