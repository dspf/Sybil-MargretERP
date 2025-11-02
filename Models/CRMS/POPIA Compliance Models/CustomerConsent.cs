using Sybil_MargretERP.Models.CRMS.Core_Customer_Models;

namespace Sybil_MargretERP.Models.CRMS.POPIA_Compliance_Models
{
    // Consent Management
    public class CustomerConsent
    {
        public Guid Id { get; set; }
        public Guid CustomerId { get; set; }
        public string ConsentType { get; set; } // Marketing, Communications, DataProcessing
        public bool ConsentGiven { get; set; }
        public DateTime ConsentGivenAt { get; set; }
        public DateTime? ConsentRevokedAt { get; set; }
        public DateTime ConsentExpiryDate { get; set; }
        public string ConsentMethod { get; set; } // WebForm, Email, InPerson
        public string ConsentText { get; set; }

        // Navigation properties
        public virtual Customer Customer { get; set; }
    }

    // Data Retention Policy
    public class DataRetentionPolicy
    {
        public Guid Id { get; set; }
        public string DataType { get; set; } // Customer, Contact, Ticket, etc.
        public int RetentionPeriodMonths { get; set; }
        public string DisposalMethod { get; set; }
        public bool IsActive { get; set; }

        // Audit fields
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
    }

    // Compliance Audit Trail
    public class ComplianceAudit
    {
        public Guid Id { get; set; }
        public string ActionType { get; set; } // DataAccess, DataModification, ConsentChange
        public string EntityType { get; set; }
        public Guid EntityId { get; set; }
        public string Description { get; set; }
        public string OldValues { get; set; }
        public string NewValues { get; set; }
        public string PerformedBy { get; set; } // User ID
        public DateTime PerformedAt { get; set; }
        public string IpAddress { get; set; }
    }
}
