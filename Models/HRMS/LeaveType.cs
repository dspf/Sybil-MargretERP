using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace Sybil_MargretERP.Models.HRMS
{
    #region Leave Management Models
    public class LeaveType
    {
        public Guid Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public LeaveCategory Category { get; set; }
        public Gender? GenderSpecific { get; set; }
        public bool ProbationApplicable { get; set; }
        public bool IsGenderSpecific { get; set; }
        public int MaxConsecutiveDays { get; set; }
        public int MaxDaysPerYear { get; set; }
        public int DocumentationThreshold { get; set; }
        public int AdvanceNoticeDays { get; set; }

        public bool IsDocumentationRequired { get; set; }
        public bool NoticePeriodApplicable { get; set; }
        public short? RequiresMedicalCertificateAfterDays { get; set; }
        public LeaveUnit MinimumLeaveUnit { get; set; }
        public bool SandwichRuleApplicable { get; set; }
        public WeekendRule WeekendCountingRule { get; set; }
        public bool CanBeNegative { get; set; }
        public decimal? MaxAccumulationDays { get; set; }
        public decimal? MaxEncashmentDays { get; set; }
        public string CarryForwardPolicy { get; set; } // JSON
        public bool RequiresManagerApproval { get; set; } = true;
        public bool RequiresHRApproval { get; set; }

        // Navigation
        public ICollection<LeavePolicy> LeavePolicies { get; set; }
        public ICollection<LeaveApplication> LeaveApplications { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
        public bool IsActive { get; internal set; }
    }

    public class LeavePolicy
    {
        public Guid Id { get; set; }
        public Guid CompanyId { get; set; }
        public Guid LeaveTypeId { get; set; }
        public EmploymentType? EmploymentType { get; set; }
        public Guid? LocationId { get; set; }

        // Updated property names to match view
        public decimal? ServiceYearsFrom { get; set; }  // Was YearsOfServiceMin
        public decimal? ServiceYearsTo { get; set; }    // Was YearsOfServiceMax

        // New properties from view
        public decimal? AnnualQuota { get; set; }
        public decimal? CarryForwardLimit { get; set; }
        public decimal? EncashmentLimit { get; set; }
        public bool IsProRata { get; set; }
        public string? AccrualFrequency { get; set; } // Monthly, Quarterly, HalfYearly, Yearly

        // Updated properties
        public decimal AccrualRatePerMonth { get; set; } // Keep existing
        public decimal? AccrualCapDays { get; set; }     // Keep existing

        public string? Name { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public Guid? PolicyDocumentId { get; set; }

        // Add missing properties from view
        public bool IsActive { get; set; }
        public bool IsDefault { get; set; }

        // Navigation
        public Company Company { get; set; }
        public LeaveType LeaveType { get; set; }
        public Location Location { get; set; }
        public EmployeeDocument PolicyDocument { get; set; }
        public ICollection<LeaveAllocation> LeaveAllocations { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public class LeaveAllocation
    {
        public Guid Id { get; set; }
        public Guid EmployeeId { get; set; }
        public Guid LeavePolicyId { get; set; }
        public AllocationMethod AllocationMethod { get; set; }
        public string AllocationSource { get; set; }
        public decimal AllocatedDays { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }

        // Navigation
        public Employee Employee { get; set; }
        public LeavePolicy LeavePolicy { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime? ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
        public int DaysAllocated { get; internal set; }
        public string Reason { get; internal set; }
        public DateTime AllocationDate { get; internal set; }
        public string AllocationType { get; internal set; }
    }

    public class LeaveBalance
    {
        public Guid Id { get; set; }
        public Guid EmployeeId { get; set; }
        public Guid LeaveTypeId { get; set; }
        public decimal OpeningBalance { get; set; }
        public decimal Accrued { get; set; }
        public decimal Consumed { get; set; }
        public decimal Encashed { get; set; }
        public decimal Adjusted { get; set; }
        public decimal ClosingBalance { get; set; }
        public DateTime BalancePeriod { get; set; }

        // Navigation
        public Employee Employee { get; set; }
        public LeaveType LeaveType { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
        public decimal CurrentBalance { get; internal set; }
        public DateTime BalanceAsOf { get; internal set; }
    }

    public class LeaveApplication
    {
        public Guid Id { get; set; }
        public Guid EmployeeId { get; set; }
        public Guid LeaveTypeId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal TotalDays { get; set; }
        public decimal TotalHours { get; set; }
        public string ApplicationNumber { get; set; }
        public string Reason { get; set; }
        public LeaveStatus Status { get; set; }
        public string StatusHistory { get; set; } // JSON
        public Guid? MedicalCertificateId { get; set; }
        public bool RequiresReplacement { get; set; }
        public bool IsHalfDay { get; set; }
        public Guid? ReplacementEmployeeId { get; set; }
        public bool SandwichRuleApplied { get; set; }

        // Navigation
        public Employee Employee { get; set; }
        public LeaveType LeaveType { get; set; }
        public EmployeeDocument MedicalCertificate { get; set; }
        public Employee ReplacementEmployee { get; set; }
        public ICollection<ApprovalInstance> ApprovalInstances { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public class LeaveCalendar
    {
        public Guid Id { get; set; }
        public Guid CompanyId { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? LocationId { get; set; }
        public int Year { get; set; }
        public string CalendarData { get; set; } // JSON

        // Navigation
        public Company Company { get; set; }
        public Department Department { get; set; }
        public Location Location { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
        public string Name { get; internal set; }
        public int CalendarYear { get; internal set; }
        public bool IsActive { get; internal set; }
    }

    public class BlockPeriod
    {
        public Guid Id { get; set; }
        public Guid LeaveCalendarId { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public string RestrictionLevel { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Reason { get; set; }
        public bool AllowExceptions { get; set; }

        // Navigation
        public LeaveCalendar LeaveCalendar { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
        public bool IsActive { get; internal set; }
    }

    public class HolidayList
    {
        public Guid Id { get; set; }
        public Guid CompanyId { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public string Year { get; set; }
        public string Description { get; set; }
        public string Country { get; set; }
        public string Province { get; set; }
        public bool IsDefault { get; set; }

        // Navigation
        public Company Company { get; set; }
        public ICollection<HolidayEntry> HolidayEntries { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
        public bool IsActive { get; internal set; }
    }

    public class HolidayEntry
    {
        public Guid Id { get; set; }
        public Guid HolidayListId { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public bool IsActive { get; set; }
        public string Description { get; set; }
        public DateTime HolidayDate { get; set; }
        public string Type { get; set; }
        public bool IsRecurring { get; set; }

        // Navigation
        public HolidayList HolidayList { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public enum LeaveCategory
    {
        Annual,
        Sick,
        FamilyResponsibility,
        Parental,
        Adoption,
        Commissioning,
        Paternity,
        Maternity,
        Study,
        Special,
        Unpaid,
        Bereavement,
        CompOff,
        Other
    }

    public enum LeaveUnit
    {
        FullDay,
        HalfDay,
        Hour
    }

    public enum WeekendRule
    {
        Exclude,
        Include,
        Conditional
    }

    public enum AllocationMethod
    {
        Manual,
        Automatic,
        Bulk
    }

    public enum LeaveStatus
    {
        Draft,
        Submitted,
        Approved,
        Rejected,
        Cancelled,
        InProgress,
        Completed
    }
    #endregion
}
