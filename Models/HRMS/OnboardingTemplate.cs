using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sybil_MargretERP.Models.HRMS
{
    #region Onboarding Models
    public class OnboardingTemplate
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Name { get; set; }

        public string Description { get; set; }

        [Required]
        public Guid CompanyId { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? DesignationId { get; set; }
        public Guid? LocationId { get; set; }
        public bool IsActive { get; set; } = true;

        [Required]
        public Guid CreatedBy { get; set; }

        // Navigation
        [ForeignKey("CompanyId")]
        public virtual Company Company { get; set; }

        [ForeignKey("DepartmentId")]
        public virtual Department Department { get; set; }

        [ForeignKey("DesignationId")]
        public virtual Designation Designation { get; set; }

        [ForeignKey("LocationId")]
        public virtual Location Location { get; set; }

        public virtual ICollection<OnboardingTask> OnboardingTasks { get; set; }
        public virtual ICollection<EmployeeOnboarding> EmployeeOnboardings { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }

    public class OnboardingTask
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid TemplateId { get; set; }

        [Required]
        [StringLength(150)]
        public string Name { get; set; }

        public string Description { get; set; }
        public OnboardingTaskCategory TaskCategory { get; set; }
        public bool Mandatory { get; set; } = true;

        [Required]
        public short TaskOrder { get; set; }

        [Column(TypeName = "decimal(4,1)")]
        public decimal? EstimatedCompletionHours { get; set; }
        public Guid? AssignedToRole { get; set; }

        // Navigation
        [ForeignKey("TemplateId")]
        public virtual OnboardingTemplate Template { get; set; }

        [ForeignKey("AssignedToRole")]
        public virtual Designation AssignedToDesignation { get; set; }

        public virtual ICollection<OnboardingTaskStatus> TaskStatuses { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }

    public class EmployeeOnboarding
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid EmployeeId { get; set; }

        [Required]
        public Guid TemplateId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? EndDate { get; set; }
        public OnboardingStatus Status { get; set; }

        // Navigation
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [ForeignKey("TemplateId")]
        public virtual OnboardingTemplate Template { get; set; }

        public virtual ICollection<OnboardingTaskStatus> TaskStatuses { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }

    public class OnboardingTaskStatus
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid EmployeeOnboardingId { get; set; }

        [Required]
        public Guid TaskId { get; set; }
        public Guid? AssignedToEmployeeId { get; set; }

        [DataType(DataType.Date)]
        public DateTime? DueDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? CompletionDate { get; set; }
        public TaskStatus Status { get; set; }
        public string Comments { get; set; }
        public Guid? EscalatedToId { get; set; }

        // Navigation
        [ForeignKey("EmployeeOnboardingId")]
        public virtual EmployeeOnboarding EmployeeOnboarding { get; set; }

        [ForeignKey("TaskId")]
        public virtual OnboardingTask Task { get; set; }

        [ForeignKey("AssignedToEmployeeId")]
        public virtual Employee AssignedToEmployee { get; set; }

        [ForeignKey("EscalatedToId")]
        public virtual Employee EscalatedTo { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }
    #endregion
}
