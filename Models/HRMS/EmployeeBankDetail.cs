using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sybil_MargretERP.Models.HRMS
{
    #region Additional Supporting Models
    public class EmployeeBankDetail
    {
        public Guid Id { get; set; }
        public Guid EmployeeId { get; set; }
        public string BankName { get; set; }
        public string AccountNumber { get; set; }
        public string AccountType { get; set; }
        public string BranchCode { get; set; }
        public string BranchName { get; set; }
        public bool IsPrimary { get; set; }

        // Navigation
        public Employee Employee { get; set; }
        public ICollection<FnfCalculation> FnfCalculations { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
        public bool IsActive { get; internal set; }
    }

    public class ReportingManager
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid EmployeeId { get; set; }

        [Required]
        public Guid ManagerId { get; set; }

        public ReportingRelationship RelationshipType { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal PercentageTime { get; set; } = 100.00m;

        public bool IsPrimary { get; set; } = false;

        [Required]
        [DataType(DataType.Date)]
        public DateTime EffectiveFrom { get; set; }

        [DataType(DataType.Date)]
        public DateTime? EffectiveTo { get; set; }

        [StringLength(500)] // ADD THIS - don't use nvarchar(max)
        public string ReasonForChange { get; set; }

        public Guid? ApprovedBy { get; set; }
        public Status Status { get; set; }

        // Navigation properties
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [ForeignKey("ManagerId")]
        public virtual Employee Manager { get; set; }

        [ForeignKey("ApprovedBy")]
        public virtual Employee ApprovedByEmployee { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
        public DateTime? DeletedAt { get; set; }
    }

    public enum ReportingRelationship
    {
        Direct,
        Indirect,
        DottedLine,
        Project
    }

    public enum WorkflowStatus
    {
        Proposed,
        Approved,
        Rejected,
        PendingApproval,
        Implemented,
        Cancelled
    }

    public enum PerformanceRating
    {
        ExceedsExpectations = 5,
        Strong = 4,
        MeetsExpectations = 3,
        NeedsImprovement = 2,
        Unsatisfactory = 1
    }
    #endregion
}
