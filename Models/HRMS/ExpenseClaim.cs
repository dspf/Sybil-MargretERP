using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace Sybil_MargretERP.Models.HRMS
{
    #region Expense Management Models
    public class ExpenseClaim
    {
        public Guid Id { get; set; }
        public Guid EmployeeId { get; set; }
        public Guid CompanyId { get; set; }
        public string ClaimNumber { get; set; }
        public DateTime ClaimDate { get; set; }
        public string Currency { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal TotalTaxAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public DateTime? ReimbursementDate { get; set; }
        public DateTime? SubmissionDate { get; set; }
        public string PaymentReference { get; set; }
        public string Purpose { get; set; }
        public ClaimStatus Status { get; set; }
        public string RejectionReason { get; set; }
        public string ClarificationRequested { get; set; }
        public string OriginalCurrency { get; set; }
        public decimal? OriginalAmount { get; set; }
        public decimal? CurrencyConversionRate { get; set; }
        public bool SupportingDocumentRequired { get; set; } = true;
        public string PaymentMode { get; set; }

        // NEW SARS-COMPLIANT PROPERTIES
        public string TaxPeriod { get; set; } // YYYY-MM for VAT reporting
        public decimal TotalVATAmount { get; set; }
        public decimal TotalInputVAT { get; set; } // Total claimable VAT
        public bool IsInputTaxClaimable { get; set; } = true;
        public DateTime? InputTaxClaimedDate { get; set; }
        public string SARSReference { get; set; }
        public string ExpenseType { get; set; } // Travel, Office, Entertainment, etc.
        public string BusinessPurpose { get; set; } // Detailed business justification
        public bool HasValidTaxInvoices { get; set; }
        public string VATComplianceStatus { get; set; } // Compliant, NonCompliant, PendingReview
        public string ComplianceNotes { get; set; }

        // Navigation
        public Employee Employee { get; set; }
        public Company Company { get; set; }
        public ICollection<ExpenseItem> ExpenseItems { get; set; }
        public ICollection<ApprovalInstance> ApprovalInstances { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime? ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public class ExpenseItem
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid ClaimId { get; set; }

        [Required]
        public Guid ClaimCategoryId { get; set; }

        public string Description { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal VatAmount { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal TaxAmount { get; set; }

        // FIXED: Changed from decimal to bool
        public bool isVatRateApplied { get; set; }

        [StringLength(20)]
        public string? VatCategoryCode { get; set; }

        [StringLength(40)]
        public string TaxInvoiceNumber { get; set; }

        public int VATRate { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal Amount { get; set; }

        public Guid? TaxAccountId { get; set; }

        [StringLength(150)]
        public string MerchantName { get; set; }

        [StringLength(80)]
        public string MerchantCity { get; set; }

        [StringLength(80)]
        public string Country { get; set; }

        [DataType(DataType.Date)]
        public DateTime ExpenseDate { get; set; }

        public string Attendees { get; set; } // JSON

        [Column(TypeName = "decimal(6,2)")]
        public decimal? MileageKm { get; set; }

        public Guid? MileageRateId { get; set; }
        public Guid? DocumentId { get; set; }

        // NEW SARS-COMPLIANT PROPERTIES
        [StringLength(100)]
        public string SupplierVATNumber { get; set; } // VAT number of the supplier

        [StringLength(100)]
        public string SupplierTaxNumber { get; set; } // Tax number of the supplier

        [StringLength(200)]
        public string SupplierAddress { get; set; } // Supplier business address

        public DateTime? TaxInvoiceDate { get; set; } // Date on the tax invoice

        public bool IsTaxInvoiceValid { get; set; } = true; // Valid for SARS input tax claim

        [StringLength(50)]
        public string VATTreatment { get; set; } // Standard, ZeroRated, Exempt, NonVAT

        public bool IsInputTaxClaimable { get; set; } = true; // Whether VAT can be claimed back

        [StringLength(20)]
        public string ExpenseCategory { get; set; } // Input, Capital, Entertainment

        public bool IsCapitalExpenditure { get; set; } // For VAT on capital items

        [StringLength(500)]
        public string SARSComplianceNotes { get; set; } // Any compliance issues or notes

        [Column(TypeName = "decimal(12,2)")]
        public decimal AmountExcludingVAT { get; set; } // Amount before VAT

        [Column(TypeName = "decimal(12,2)")]
        public decimal AmountIncludingVAT { get; set; } // Amount including VAT

        // Navigation properties
        [ForeignKey("ClaimId")]
        public virtual ExpenseClaim ExpenseClaim { get; set; }

        [ForeignKey("ClaimCategoryId")]
        public virtual ClaimCategory ClaimCategory { get; set; }

        [ForeignKey("MileageRateId")]
        public virtual MileageRate MileageRate { get; set; }

        [ForeignKey("DocumentId")]
        public virtual EmployeeDocument Document { get; set; }

        public virtual ICollection<TaxCalculation> TaxCalculations { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }
    public class ClaimCategory
    {
        public Guid Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool TaxApplicable { get; set; }
        public bool RequiresReceipt { get; set; }
        public bool IsActive { get; set; }

        // NEW SARS-COMPLIANT PROPERTIES
        public bool VATApplicable { get; set; } = true;
        public string VATTreatment { get; set; } // Standard, ZeroRated, Exempt
        public bool InputTaxClaimable { get; set; } = true;
        public string SARSRequirementCode { get; set; } // SARS category code
        public bool RequiresTaxInvoice { get; set; } = true;
        public decimal VATRate { get; set; } = 15.00m;
        public string BusinessPurposeTemplate { get; set; } // Template for business justification
        public string DocumentationRequirements { get; set; } // JSON of required docs

        // Navigation
        public ICollection<ExpenseItem> ExpenseItems { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }
    public class ApprovalWorkflow
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public Guid CompanyId { get; set; }
        public bool IsDefault { get; set; }
        public int? AutoEscalationMinutes { get; set; }
        public bool ParallelApprovalsAllowed { get; set; }
        public bool IsActive { get; set; }
        public string ConditionalRoutingRules { get; set; } // JSON

        // Navigation
        public Company Company { get; set; }
        public ICollection<ApprovalLevel> ApprovalLevels { get; set; }
        public ICollection<ApprovalInstance> ApprovalInstances { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
        public Prioritys priority { get; set; }
        public string WorkflowType { get; internal set; }
    }
    public enum Prioritys { 
        Low,
        Medium,
        High,
        Normal,
        Urgent
    }
    public class ApprovalLevel
    {
        public Guid Id { get; set; }
        public Guid WorkflowId { get; set; }
        public int LevelOrder { get; set; }
        public string? Priority { get; set; }
        public string? Name { get; set; }
        public ApproverType ApproverType { get; set; }
        public Guid? ApproverReferenceId { get; set; }
        public int? EscalationAfterMinutes { get; set; }
        public Status Status { get; set; }

        // Navigation
        public ApprovalWorkflow Workflow { get; set; }
        public ICollection<ApprovalInstance> ApprovalInstances { get; set; }

        // Audit
        public DateTime? CreatedAt { get; set; }
        public int? SequenceNumber { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
        public Guid ApproverRoleId { get; internal set; }
    }

    public class ApprovalInstance
    {
        public Guid Id { get; set; }
        public Guid WorkflowId { get; set; }
        public string? RelatedEntityType { get; set; }
        public string? Name { get; set; }
        public Guid RelatedEntityId { get; set; }
        public Guid ApprovalLevelId { get; set; }
        public Guid ApproverId { get; set; }
        public string? Priority { get; set; }
        public string? AutomatedReminders { get; set; } // JSON
        public ApprovalDecision Decision { get; set; }
        public DateTime? DecisionDate { get; set; }
        public string? Comments { get; set; }
        public string? EntityType { get; set; }
        public string? SequenceNumber { get; set; }
        // Navigation
        public ApprovalWorkflow Workflow { get; set; }
        public ApprovalLevel ApprovalLevel { get; set; }
        public Employee Approver { get; set; }
        public ExpenseClaim ExpenseClaim { get; set; }
        public Status status { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
        public Guid EntityId { get; internal set; }
        public Guid EmployeeId { get; internal set; }
    }
    public enum Status {
        Active,
        Inactive,
        Deleted,
        Pending,
        Approved,
        Rejected,
        Settled
    }

    public class AdvanceRequest
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid EmployeeId { get; set; }

        [Required]
        public Guid CompanyId { get; set; }

        [Required]
        [StringLength(40)]
        public string RequestNumber { get; set; }

        [DataType(DataType.Date)]
        public DateTime RequestDate { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal RequestAmount { get; set; }

        [Required]
        [StringLength(3)]
        public string Currency { get; set; } = "ZAR";

        [Required]
        [StringLength(500)]
        public string Purpose { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal AdvanceBalance { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal OutstandingAmount { get; set; }

        // New properties for create functionality
        [StringLength(20)]
        public AdvanceType AdvanceTypes { get; set; } // Travel, Project, Emergency, Other

        [DataType(DataType.Date)]
        public DateTime? ExpectedSettlementDate { get; set; }

        [StringLength(50)]
        public RepaymentTerms RepaymentTerm { get; set; }  // OneTime, Monthly, Quarterly, Custom

        public int? NumberOfInstallments { get; set; } = 1;

        public bool InterestApplicable { get; set; } = false;

        [Column(TypeName = "decimal(5,2)")]
        public decimal? InterestRate { get; set; }

        [StringLength(1000)]
        public string Notes { get; set; }

        // JSON properties
        public string RepaymentSchedule { get; set; }

        public ClaimStatus Status { get; set; } 

        // Navigation properties
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        [ForeignKey("CompanyId")]
        public virtual Company Company { get; set; }

        public virtual ICollection<AdvanceSettlement> Settlements { get; set; }
        public virtual ICollection<ApprovalInstance> ApprovalInstances { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
        public string RepaymentTerms { get; internal set; }

        // Constructor to initialize collections
        public AdvanceRequest()
        {
            Settlements = new HashSet<AdvanceSettlement>();
            ApprovalInstances = new HashSet<ApprovalInstance>();
        }
    }

    // Additional enum for Advance Types (add this to your enums)
    public enum AdvanceType
    {
        Travel,
        Project,
        Emergency,
        Other
    }

    // Additional enum for Repayment Terms (add this to your enums)
    public enum RepaymentTerms
    {
        OneTime,
        Monthly,
        Quarterly,
        Custom
    }

    public class AdvanceSettlement
    {
        public Guid Id { get; set; }
        public Guid AdvanceRequestId { get; set; }
        public Guid? ExpenseClaimId { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal SettlementAmount { get; set; }
        public decimal BalanceAfter { get; set; }
        public DateTime SettlementDate { get; set; }
        public ClaimStatus Status { get; set; }

        // Navigation
        public AdvanceRequest AdvanceRequest { get; set; }
        public ExpenseClaim ExpenseClaim { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public class TaxCalculation
    {
        [Key]
        public Guid Id { get; set; }

        public Guid? ExpenseItemId { get; set; }

        [StringLength(100)]
        public string TaxJurisdiction { get; set; }

        [StringLength(100)]
        public string TaxExemptionCertificate { get; set; }

        public string CalculationBreakdown { get; set; } // JSON

        // NEW SARS-COMPLIANT PROPERTIES
        public int VATRate { get; set; } = 15;

        [Column(TypeName = "decimal(12,2)")]
        public decimal VATAmount { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal TaxableAmount { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal TotalAmount { get; set; }

        public bool IsVATInclusive { get; set; } = true;

        [StringLength(50)]
        public string VATCategory { get; set; } // Standard, Zero, Exempt

        public bool IsInputTaxEligible { get; set; } = true;

        [StringLength(500)]
        public string SARSComplianceCheck { get; set; } // JSON of compliance checks

        public DateTime CalculationDate { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("ExpenseItemId")]
        public virtual ExpenseItem ExpenseItem { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
        public Guid ModifiedBy { get; set; }
    }
    public class MileageRate
    {
        public Guid Id { get; set; }
        public Guid CompanyId { get; set; }
        public string VehicleType { get; set; }
        public decimal RatePerKm { get; set; }
        public string Currency { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public string Location { get; set; }
        public bool IsActive { get; set; }

        // Navigation
        public Company Company { get; set; }
        public ICollection<ExpenseItem> ExpenseItems { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public class PerDiemRate
    {
        public Guid Id { get; set; }
        public Guid CompanyId { get; set; }
        public string Location { get; set; }
        public decimal RateAmount { get; set; }
        public string Currency { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public bool IsActive { get; set; }

        // Navigation
        public Company Company { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public enum ClaimStatus
    {
        Draft,
        Submitted,
        UnderReview,
        Approved,
        Rejected,
        Paid,
        Deleted,
        Closed,
        Pending,
        Settled
    }
    public enum ExpenseType
    {
        Travel,
        Accommodation,
        Meals,
        OfficeSupplies,
        Entertainment,
        ProfessionalFees,
        MotorVehicle,
        Communications,
        Training,
        Other
    }

    public enum VATTreatment
    {
        Standard,
        ZeroRated,
        Exempt,
        NonVAT,
        CapitalGoods,
        InputTaxed
    }

    public enum VATComplianceStatus
    {
        Compliant,
        NonCompliant,
        PendingReview,
        RequiresClarification,
        Rejected
    }

    public enum ExpenseCategory
    {
        Input,
        Capital,
        Entertainment,
        Staff,
        Administrative,
        Operational
    }
    public enum ApproverType
    {
        Role,
        Employee,
        DepartmentHead
    }

    public enum ApprovalDecision
    {
        Pending,
        Approved,
        Rejected,
        ClarificationRequested,
        Escalated
    }
    // Add to your existing enums
    public enum VATCategory
    {
        Standard,
        ZeroRated,
        Exempt,
        NonVAT
    }

    public enum TaxInvoiceType
    {
        TaxInvoice,
        VATInvoice,
        CreditNote,
        DebitNote,
        Receipt
    }

    public enum SubmissionStatus
    {
        Draft,
        Submitted,
        Processing,
        Accepted,
        Rejected,
        Amended
    }

    public enum VATRegistrationType
    {
        Compulsory,
        Voluntary,
        NonVAT
    }

    public enum BusinessType
    {
        SoleProprietor,
        Partnership,
        Company,
        CloseCorporation,
        Trust,
        NonProfit
    }
    #endregion
}
