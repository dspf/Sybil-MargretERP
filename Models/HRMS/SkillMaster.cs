using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sybil_MargretERP.Models.HRMS
{
    #region Talent & Capability Models
    public class SkillMaster
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [StringLength(40)]
        public string Code { get; set; }

        [Required]
        [StringLength(120)]
        public string Name { get; set; }

        public string Description { get; set; }

        [StringLength(80)]
        public string Category { get; set; }
        public bool IsCertification { get; set; } = false;
        public bool IsActive { get; set; } = true;

        // Navigation
        public virtual ICollection<EmployeeSkill> EmployeeSkills { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }

    public class EmployeeSkill
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid EmployeeId { get; set; }

        [Required]
        public Guid SkillId { get; set; }

        public int ProficiencyLevels { get; set; }

        public string? Comments { get; set; }

        public bool IsCertified { get; set; }

        [Column(TypeName = "decimal(4,1)")]
        public decimal YearsOfExperience { get; set; } = 0;

        [DataType(DataType.Date)]
        public DateTime? LastUsedDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? CertificationDate { get; set; }

        [StringLength(150)]
        public string? CertificationReference { get; set; }

        public CertificationAuthority CertificationAuthoritys { get; set; }
        public Guid? ValidatedBy { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ValidationDate { get; set; }
        public bool IsPrimarySkill { get; set; } = false;

        // Navigation
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [ForeignKey("SkillId")]
        public virtual SkillMaster Skill { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }

    public class EmployeeEducation
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid EmployeeId { get; set; }

        [Required]
        [StringLength(150)]
        public string InstitutionName { get; set; }

        public QualificationType QualificationType { get; set; }

        [StringLength(150)]
        public string FieldOfStudy { get; set; }

        public bool IsVerified { get; set; } = false;

        public string? Comments { get; set; }

        public NQFLevel Level { get; set; }

        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? CompletionDate { get; set; }

        [StringLength(40)]
        public string Grade { get; set; }

        [StringLength(60)]
        public string AccreditationNumber { get; set; }
        public Guid? DocumentId { get; set; }
        public VerificationStatus VerificationStatus { get; set; }
        public Guid? VerifiedBy { get; set; }
        public DateTime? VerifiedAt { get; set; }

        // Navigation
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [ForeignKey("DocumentId")]
        public virtual EmployeeDocument Document { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }
     

    #endregion
}
