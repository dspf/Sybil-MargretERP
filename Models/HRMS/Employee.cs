using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;


namespace Sybil_MargretERP.Models.HRMS
{


    #region Core Employee Models
    public class Employee
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [StringLength(30)]
        public string EmployeeNumber { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(255)]
        public string WorkEmail { get; set; }

        [EmailAddress]
        [StringLength(255)]
        public string CompanyEmailAlias { get; set; }

        [Required]
        [StringLength(100)]
        public string FirstName { get; set; }

        [StringLength(100)]
        public string MiddleName { get; set; }

        [Required]
        [StringLength(100)]
        public string LastName { get; set; }

        [StringLength(300)]
        public string FullName { get; set; }

        public EmploymentType EmploymentType { get; set; }
        public EmployeeStatus Status { get; set; }

        [DataType(DataType.Date)]
        public DateTime StatusEffectiveDate { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime JoiningDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ProbationEndDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ConfirmationDate { get; set; }

        public short? NoticePeriodDays { get; set; }

        [DataType(DataType.Date)]
        public DateTime? TerminationDate { get; set; }

        public string TerminationReason { get; set; }
        public bool EligibleForRehire { get; set; } = false;

        [Required]
        [DataType(DataType.Date)]
        public DateTime DateOfBirth { get; set; }

        [Required]
        [StringLength(100)]
        public string Nationality { get; set; }

        [StringLength(20)]
        public string SAIdNumber { get; set; }

        public TaxStatus TaxStatus { get; set; }
        public UIFStatus UIFStatus { get; set; }

        // Encrypted field for POPIA compliance
        public string EmploymentEquityRace { get; set; }

        public DisabilityStatus DisabilityStatus { get; set; }
        public string DisabilityDetails { get; set; }
        public bool UnionMembership { get; set; } = false;

        [StringLength(150)]
        public string BargainingCouncilName { get; set; }

        // Foreign Keys ONLY - NO navigation properties for these
        public Guid? ReportingManagerId { get; set; }
        public Guid CompanyId { get; set; }
        public Guid? CurrentDepartmentId { get; set; }
        public Guid? CurrentDesignationId { get; set; }

        // Navigation Properties - ONLY KEEP SIMPLE ONES THAT WORK
        [ForeignKey("CompanyId")]
        public virtual Company Company { get; set; }

        [ForeignKey("CurrentDepartmentId")]
        public virtual Department CurrentDepartment { get; set; }

        [ForeignKey("CurrentDesignationId")]
        public virtual Designation CurrentDesignation { get; set; }

        // Collections - KEEP THESE (they work fine)
       
        public virtual ICollection<EmergencyContact> EmergencyContacts { get; set; }
        public virtual ICollection<EmployeeDocument> EmployeeDocuments { get; set; }
        public virtual ICollection<EmployeeSkill> EmployeeSkills { get; set; }
        public virtual ICollection<EmployeeEducation> EmployeeEducations { get; set; }


        public virtual EmployeeProfile EmployeeProfile { get; set; }

        // REMOVE THESE COLLECTIONS TEMPORARILY:
        // public virtual ICollection<ReportingManager> ReportingManagers { get; set; }
        // public virtual ICollection<ReportingManager> ManagedEmployees { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
        public DateTime? DeletedAt { get; set; }
        public string? Position { get; internal set; }
    }



    public class Location
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid CompanyId { get; set; }

        [Required]
        [StringLength(120)]
        public string Name { get; set; }

        [Required]
        [StringLength(150)]
        public string AddressLine1 { get; set; }

        [StringLength(150)]
        public string AddressLine2 { get; set; }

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

        [Column(TypeName = "decimal(10,7)")]
        public decimal? Latitude { get; set; }

        [Column(TypeName = "decimal(10,7)")]
        public decimal? Longitude { get; set; }
        public Status Status { get; set; } 
        public bool IsActive { get; set; } = true;

        // Navigation properties - ONLY SIMPLE ONES
        [ForeignKey("CompanyId")]
        public virtual Company Company { get; set; }

        // REMOVE problematic collections:
        // public virtual ICollection<Employee> Employees { get; set; }
        // public virtual ICollection<Transfer> TransfersAsOldLocation { get; set; }
        // public virtual ICollection<Transfer> TransfersAsNewLocation { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }


    public class EmployeeProfile
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid EmployeeId { get; set; }

        [EmailAddress]
        [StringLength(255)]
        public string? PersonalEmail { get; set; }

        public Gender Gender { get; set; }

        public string? BankName { get; set; }

        public string? AccountNumber { get; set; }
        public string? BranchCode { get; set; }

        [StringLength(50)]
        public string? GenderCustom { get; set; }

        public MaritalStatus MaritalStatus { get; set; }

        [StringLength(120)]
        public string? PlaceOfBirth { get; set; }

        // Encrypted field
        [StringLength(50)]
        public string? PassportNumber { get; set; }

        [StringLength(50)]
        public string? PhoneNumber { get; set; }
        public string? EmergencyContactName { get; set; }
        public string? EmergencyContactRelationship { get; set; }
        public string? EmergencyContactPhone { get; set; }

        [DataType(DataType.Date)]
        public DateTime? PassportExpiry { get; set; }

        [StringLength(80)]
        public string? VisaType { get; set; }

        [DataType(DataType.Date)]
        public DateTime? VisaExpiry { get; set; }

        [StringLength(30)]
        public string? SARS_TaxNumber { get; set; }

        [StringLength(30)]
        public string? UIF_ReferenceNumber { get; set; }

        [StringLength(30)]
        public string? DrivingLicenseNumber { get; set; }

        [DataType(DataType.Date)]
        public DateTime? DrivingLicenseExpiry { get; set; }

        public string? ProfilePhotoUrl { get; set; }

        [StringLength(120)]
        public string? LinkedInHandle { get; set; }

        [StringLength(120)]
        public string? TwitterHandle { get; set; }

        [Required]
        [StringLength(150)]
        public string? AddressLine1 { get; set; }

        [StringLength(150)]
        public string? AddressLine2 { get; set; }

        [Required]
        [StringLength(80)]
        public string? City { get; set; }

        [StringLength(80)]
        public string? State { get; set; }

        [Required]
        [StringLength(20)]
        public string? PostalCode { get; set; }

        [Required]
        [StringLength(80)]
        public string? Country { get; set; }

        public short DependentsCount { get; set; } = 0;
        public DisabilityStatus DisabilityStatus { get; set; }
        public string? DisabilityDetails { get; set; }

        // Navigation
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }

    public class EmergencyContact
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid EmployeeId { get; set; }

        [Required]
        [StringLength(120)]
        public string Name { get; set; }

        [Required]
        [StringLength(80)]
        public string Relationship { get; set; }

        [Required]
        [StringLength(30)]
        public string PhoneNumber { get; set; }

        [StringLength(30)]
        public string? AlternatePhone { get; set; }

        public bool IsPrimary { get; set; }
        public string? PostalCode { get; set; }

        [EmailAddress]
        [StringLength(255)]
        public string? Email { get; set; }

        public short Priority { get; set; } = 1;

        [StringLength(150)]
        public string? AddressLine1 { get; set; }

        [StringLength(150)]
        public string? AddressLine2 { get; set; }

        [StringLength(20)]
        public string? FullName { get; set; }

        [StringLength(80)]
        public string? City { get; set; }

        [StringLength(80)]
        public string? Country { get; set; }

        // Navigation
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }

    public class EmployeeDocument
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid EmployeeId { get; set; }

        [Required]
        public Guid DocumentTypeId { get; set; }
        public string Tags { get; set; } = string.Empty;
        public DocumentCategory Category { get; set; }

        [StringLength(80)]
        public string DocumentNumber { get; set; }

        [StringLength(150)]
        public string IssuingAuthority { get; set; }

        [StringLength(80)]
        public string IssuingCountry { get; set; }

        [DataType(DataType.Date)]
        public DateTime? IssueDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ExpiryDate { get; set; }

        [Required]
        [StringLength(150)]
        public string DocumentName { get; set; }

        [Required]
        public string StoragePath { get; set; }

        public string Comments { get; set; }
        public bool IsConfidential { get; set; }

        [Required]
        [StringLength(255)]
        public string OriginalFilename { get; set; }

        [Required]
        [StringLength(100)]
        public string MimeType { get; set; }

        public long FileSizeBytes { get; set; }
        public int VersionNumber { get; set; } = 1;
        public Guid? SupersededById { get; set; }

        [DataType(DataType.Date)]
        public DateTime? VerifiedDate { get; set; }
        public Guid? VerifiedBy { get; set; }
        public string VerificationNotes { get; set; }
        public short ReminderBeforeDays { get; set; } = 0;
        public ConfidentialityLevel ConfidentialityLevel { get; set; }
        public DocumentStatus Status { get; set; }

        [Required]
        public Guid UploadedBy { get; set; }

        // Navigation
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [ForeignKey("DocumentTypeId")]
        public virtual DocumentType DocumentType { get; set; }

        [ForeignKey("SupersededById")]
        public virtual EmployeeDocument SupersededBy { get; set; }

        public virtual ICollection<EmployeeDocument> Supersedes { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
        public DateTime? DeletedAt { get; set; }
        public string FileName { get; internal set; }
        public long FileSize { get; internal set; }
        public DateTime UploadedAt { get; internal set; }
        public bool IsVerified { get; internal set; }
    }

    public class DocumentType
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [StringLength(120)]
        public string Name { get; set; }
        public string FileType { get; set; }

        public string Description { get; set; }
        public bool RequiresExpiry { get; set; } = false;
        public string[] AllowedExtensions { get; set; }

        [Column(TypeName = "decimal(6,2)")]
        public decimal? MaxFileSizeMb { get; set; }
        public bool IsActive { get; set; } = true;

        // Navigation
        public virtual ICollection<EmployeeDocument> EmployeeDocuments { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }
    #endregion
}
