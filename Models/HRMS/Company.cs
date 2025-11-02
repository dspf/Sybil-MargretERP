using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sybil_MargretERP.Models.HRMS
{
    #region Organization Structure Models
    public class Company
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [StringLength(40)]
        public string Code { get; set; }

        [Required]
        [StringLength(200)]
        public string LegalName { get; set; }

        [StringLength(200)]
        public string TradingName { get; set; }

        public LegalEntityType LegalEntityType { get; set; }

        [StringLength(60)]
        public string RegistrationNumber { get; set; }

        [StringLength(20)]
        public string IncomeTaxReferenceNumber { get; set; }

        [StringLength(20)]
        public string VAT_Number { get; set; }

        [StringLength(50)]
        public string BargainingCouncilRegistration { get; set; }

        [Required]
        [StringLength(150)]
        public string HeadOfficeAddressLine1 { get; set; }

        [StringLength(150)]
        public string HeadOfficeAddressLine2 { get; set; }

        [Required]
        [StringLength(80)]
        public string City { get; set; }

        [StringLength(80)]
        public string Province { get; set; }

        [Required]
        [StringLength(20)]
        public string PostalCode { get; set; }

        [Required]
        [StringLength(80)]
        public string Country { get; set; } = "South Africa";

        [Required]
        [StringLength(50)]
        public string Timezone { get; set; }

        [Required]
        [StringLength(3)]
        public string DefaultCurrency { get; set; }

        public string[] SupportedCurrencies { get; set; }

        [StringLength(30)]
        public string PhoneNumber { get; set; }

        [StringLength(30)]
        public string FaxNumber { get; set; }

        [EmailAddress]
        [StringLength(255)]
        public string Email { get; set; }

        [StringLength(120)]
        public string Website { get; set; }

        [DataType(DataType.Date)]
        public DateTime FiscalYearStart { get; set; }

        public AccountingMethod AccountingMethod { get; set; }
        public string LogoUrl { get; set; }
        public Guid? ParentCompanyId { get; set; }
        public Status Status { get; set; }

        // Navigation
        [ForeignKey("ParentCompanyId")]
        public virtual Company ParentCompany { get; set; }

        public virtual ICollection<Company> Subsidiaries { get; set; }
        public virtual ICollection<Department> Departments { get; set; }
        public virtual ICollection<Employee> Employees { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
        public DateTime? DeletedAt { get; set; }
    }

    public class Department
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid CompanyId { get; set; }

        [Required]
        [StringLength(40)]
        public string DepartmentCode { get; set; }

        [Required]
        [StringLength(150)]
        public string Name { get; set; }

        public string Description { get; set; }
        public DepartmentType DepartmentType { get; set; }
        public Guid? ParentDepartmentId { get; set; }

        // Foreign keys only - NO navigation properties for these
        public Guid? DepartmentHeadId { get; set; }
        public Guid? DefaultApproverId { get; set; }

        [StringLength(40)]
        public string CostCenterCode { get; set; }

        [StringLength(120)]
        public string Location { get; set; }

        [Column(TypeName = "decimal(14,2)")]
        public decimal? BudgetAmount { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime EffectiveFrom { get; set; }

        [DataType(DataType.Date)]
        public DateTime? EffectiveTo { get; set; }
        public Status Status { get; set; }

        // Navigation properties that work fine
        [ForeignKey("CompanyId")]
        public virtual Company Company { get; set; }

        [ForeignKey("ParentDepartmentId")]
        public virtual Department ParentDepartment { get; set; }

        public virtual ICollection<Department> ChildDepartments { get; set; }
        public virtual ICollection<DepartmentDesignation> DepartmentDesignations { get; set; }
        public virtual ICollection<Employee> Employees { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }

        // Navigation properties as methods (not mapped to database)
        [NotMapped]
        public Employee DepartmentHead => GetDepartmentHeadAsync().Result; // Use async in real scenarios

        [NotMapped]
        public Employee DefaultApprover => GetDefaultApproverAsync().Result; // Use async in real scenarios

        // Methods to load related entities
        public async Task<Employee> GetDepartmentHeadAsync()
        {
            // This would be implemented in your service/repository layer
            // For now, return null - you'll implement this based on your data access pattern
            return null;
        }

        public async Task<Employee> GetDefaultApproverAsync()
        {
            // This would be implemented in your service/repository layer
            // For now, return null - you'll implement this based on your data access pattern
            return null;
        }
    }

    public class Designation
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [StringLength(40)]
        public string Code { get; set; }

        [Required]
        [StringLength(150)]
        public string Name { get; set; }

        public string Description { get; set; }

        [Required]
        public Guid JobFamilyId { get; set; }

        [Required]
        public Guid CareerLevelId { get; set; }
        public Guid? ReportsToDesignationId { get; set; }
        public NQFLevel? RequiredEducationLevel { get; set; }

        [Column(TypeName = "decimal(4,1)")]
        public decimal? RequiredExperienceYears { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal? MinSalary { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal? MaxSalary { get; set; }

        [StringLength(3)]
        public string Currency { get; set; }
        public short? JobLevel { get; set; }
        public Status Status { get; set; } 
        public int? BudgetedHeadcount { get; set; }

        // Navigation
        [ForeignKey("JobFamilyId")]
        public virtual JobFamily JobFamily { get; set; }

        [ForeignKey("CareerLevelId")]
        public virtual CareerLevel CareerLevel { get; set; }

        [ForeignKey("ReportsToDesignationId")]
        public virtual Designation ReportsToDesignation { get; set; }

        public virtual ICollection<Designation> ReportingDesignations { get; set; }
        public virtual ICollection<DepartmentDesignation> DepartmentDesignations { get; set; }
        public virtual ICollection<Employee> Employees { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }

    public class DepartmentDesignation
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid DepartmentId { get; set; }

        [Required]
        public Guid DesignationId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime EffectiveFrom { get; set; }

        [DataType(DataType.Date)]
        public DateTime? EffectiveTo { get; set; }
        public bool IsPrimary { get; set; } = false;

        // Navigation
        [ForeignKey("DepartmentId")]
        public virtual Department Department { get; set; }

        [ForeignKey("DesignationId")]
        public virtual Designation Designation { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }

    public class JobFamily
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [StringLength(40)]
        public string Code { get; set; }

        [Required]
        [StringLength(150)]
        public string Name { get; set; }

        public string Description { get; set; }
        public bool IsActive { get; set; } = true;

        // Navigation
        public virtual ICollection<Designation> Designations { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }

    public class CareerLevel
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [StringLength(40)]
        public string Code { get; set; }

        [Required]
        [StringLength(150)]
        public string Name { get; set; }

        public string Description { get; set; }
        public bool IsActive { get; set; } = true;

        // Navigation
        public virtual ICollection<Designation> Designations { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }
    #endregion
}
