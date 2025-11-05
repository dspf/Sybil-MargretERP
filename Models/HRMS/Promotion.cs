using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sybil_MargretERP.Models.HRMS
{
    #region Mobility Models
    public class Promotion
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid EmployeeId { get; set; }
        public Guid? RequestId { get; set; }

        [Required]
        public Guid OldDesignationId { get; set; }

        [Required]
        public Guid NewDesignationId { get; set; }

        [Required]
        public Guid OldDepartmentId { get; set; }

        [Required]
        public Guid NewDepartmentId { get; set; }

        [Required]
        [Column(TypeName = "decimal(12,2)")]
        public decimal OldSalaryAmount { get; set; }

        [Required]
        [Column(TypeName = "decimal(12,2)")]
        public decimal NewSalaryAmount { get; set; }

        [Required]
        [StringLength(3)]
        public string SalaryCurrency { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal IncrementPercentage { get; set; }
        public PerformanceRating? PerformanceRating { get; set; }
        public Guid? NewCareerLevelId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime AnnouncementDate { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime EffectiveDate { get; set; }

        public string? PerformanceRemarks { get; set; }

        [Required]
        public string Justification { get; set; }
        public WorkflowStatus Status { get; set; }
        public Guid? ApprovedBy { get; set; }
        public string LetterUrl { get; set; }

        public string? Reason { get; set; }

        // Navigation
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [ForeignKey("OldDesignationId")]
        public virtual Designation OldDesignation { get; set; }

        [ForeignKey("NewDesignationId")]
        public virtual Designation NewDesignation { get; set; }

        [ForeignKey("OldDepartmentId")]
        public virtual Department OldDepartment { get; set; }

        [ForeignKey("NewDepartmentId")]
        public virtual Department NewDepartment { get; set; }

        [ForeignKey("NewCareerLevelId")]
        public virtual CareerLevel NewCareerLevel { get; set; }

        public int NoticePeriodDays { get; set; }
        public int ProbationPeriodDays { get; set; }

        [ForeignKey("ApprovedBy")]
        public virtual Employee ApprovedByEmployee { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
        public decimal? SalaryChange { get; internal set; }
    }

    public class Transfer
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid EmployeeId { get; set; }

        public Guid? RequestId { get; set; }

        [Required]
        public Guid OldDepartmentId { get; set; }

        [Required]
        public Guid NewDepartmentId { get; set; }

        [Required]
        public Guid OldLocationId { get; set; }

        [Required]
        public Guid NewLocationId { get; set; }

        [Required]
        public Guid OldReportingManagerId { get; set; }

        [Required]
        public Guid NewReportingManagerId { get; set; }

        public bool IsPermanent { get; set; } = true;

        public bool IsTemporary { get; set; } = false;
        public string? AllowancesChange { get; set; }



        [Required]
        [DataType(DataType.Date)]
        public DateTime AnnouncementDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? EndDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? EffectiveDate { get; set; }

        [Required]
        public string? TransferReason { get; set; }

        public WorkflowStatus Status { get; set; }

        public Guid? ApprovedBy { get; set; }
        public string? LetterUrl { get; set; }

        // Navigation properties - ADD THESE MISSING PROPERTIES:
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [ForeignKey("OldDepartmentId")]
        public virtual Department OldDepartment { get; set; }

        [ForeignKey("NewDepartmentId")]
        public virtual Department NewDepartment { get; set; }

        [ForeignKey("OldLocationId")]
        public virtual Location OldLocation { get; set; }

        [ForeignKey("NewLocationId")]
        public virtual Location NewLocation { get; set; }

        [ForeignKey("OldReportingManagerId")]
        public virtual Employee OldReportingManager { get; set; }

        [ForeignKey("NewReportingManagerId")]
        public virtual Employee NewReportingManager { get; set; }

        [ForeignKey("ApprovedBy")]
        public virtual Employee ApprovedByEmployee { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }




    #region Enums
    public enum EmploymentType
    {
        FullTime,
        PartTime,
        Contract,
        Intern,
        Seasonal,
        Temp
    }

    public enum EmployeeStatus
    {
        Active,
        Inactive,
        OnProbation,
        OnNotice,
        OnLeave,
        Onboarding,
        Suspended,
        Terminated,
        Resigned,
        LongLeave
    }

    public enum TaxStatus
    {
        Resident,
        NonResident,
        Exempt,
        Unknown
    }

    public enum UIFStatus
    {
        Active,
        Exempt,
        Suspended
    }

    public enum DisabilityStatus
    {
        None,
        Declared,
        Undeclared,
        PreferNotToSay
    }

    public enum Gender
    {
        Male,
        Female,
        NonBinary,
        Other,
        PreferNotToSay
    }

    public enum MaritalStatus
    {
        Single,
        Married,
        Divorced,
        Widowed,
        Other
    }

    public enum DocumentCategory
    {
        Personal,
        Employment,
        Compliance,
        Immigration,
        Medical
    }

    public enum ConfidentialityLevel
    {
        Public,
        Internal,
        Confidential,
        HighlyConfidential
    }

    public enum DocumentStatus
    {
        Valid,
        inValid,
        Pending,
        UnderReview,
        PendingReview,
        Rejected,
        Expired,
        Revoked,
        Archived
    }

    public enum CertificationAuthority
    {
        Beginner,
        Intermediate,
        Advanced,
        Expert,
        Master
    }

    public enum ProficiencyLevel
    {
        Beginner,
        Intermediate,
        Advanced,
        Expert,
        Master
    }

    public enum QualificationType
    {
        Degree,
        Diploma,
        Certificate,
        Matric,
        Postgraduate,
        Other
    }

    public enum NQFLevel
    {
        Level1 = 1,
        Level2 = 2,
        Level3 = 3,
        Level4 = 4,
        Level5 = 5,
        Level6 = 6,
        Level7 = 7,
        Level8 = 8,
        Level9 = 9,
        Level10 = 10
    }

    public enum VerificationStatus
    {
        Pending,
        InProgress,
        Verified,
        Rejected
    }

    public enum LegalEntityType
    {
        PTYLTD,
        CC,
        Partnership,
        Trust,
        NPO,
        Government,
        Other
    }

    public enum AccountingMethod
    {
        Accrual,
        Cash
    }

   

    public enum DepartmentType
    {
        Operations,
        Support,
        Sales,
        Corporate,
        Project,
        SharedService,
        Other
    }

    public enum OnboardingTaskCategory
    {
        ITSetup,
        HRPaperwork,
        Facilities,
        Training,
        Compliance,
        Other
    }

    public enum OnboardingStatus
    {
        NotStarted,
        InProgress,
        Completed,
        OnHold,
        Cancelled
    }

    public enum TaskStatus
    {
        Pending,
        InProgress,
        Completed,
        Overdue,
        OnHold,
        Cancelled,
        Waived
    }

 

    #endregion
    #endregion
}
