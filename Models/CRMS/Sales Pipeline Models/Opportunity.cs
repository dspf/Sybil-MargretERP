using Sybil_MargretERP.Models.CRMS.Core_Customer_Models;
using Sybil_MargretERP.Models.HRMS;

namespace Sybil_MargretERP.Models.CRMS.Sales_Pipeline_Models
{
    public enum SalesStage
    {
        Prospecting,
        Qualification,
        NeedsAnalysis,
        Proposal,
        ValueProposition,
        Negotiation,
        ClosedWon,
        ClosedLost
    }

    public enum LostReason
    {
        Price,
        Competition,
        Features,
        Timing,
        Budget,
        DecisionMakerChange,
        Other
    }

    // Opportunity Tracking (SA Sales Cycle)
   

    // Opportunity Contact Role (Junction table)
    public class OpportunityContactRole
    {
        public Guid Id { get; set; }
        public Guid OpportunityId { get; set; }
        public Guid CustomerContactId { get; set; }
        public string Role { get; set; } // Decision Maker, Influencer, etc.
        public bool IsPrimary { get; set; }

        // Navigation properties
       
        public virtual CustomerContact CustomerContact { get; set; }
    }

    public enum QuotationStatus
    {
        Draft,
        Sent,
        Accepted,
        Rejected,
        Expired,
        Declined
    }

    // Quotation Management with VAT
    public class Quotation
    {
        public Guid Id { get; set; }
        public string QuotationNumber { get; set; }
        public Guid CustomerId { get; set; }
        public Guid? OpportunityId { get; set; }
        public DateTime QuotationDate { get; set; }
        public DateTime ExpiryDate { get; set; }
        public string Currency { get; set; } = "ZAR";
        public decimal SubtotalAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public QuotationStatus Status { get; set; }
        public decimal VatRate { get; set; } = 15.00m;
        public string TermsAndConditions { get; set; }

        // Audit fields
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }

        // Navigation properties
        public virtual Customer Customer { get; set; }
        public virtual ICollection<QuotationItem> QuotationItems { get; set; }
        public DateTime ModifiedAt { get; internal set; }
        public string ModifiedBy { get; internal set; }

        // NEW SARS-COMPLIANT PROPERTIES
        public bool IsZeroRated { get; set; }
        public bool IsExempt { get; set; }
        public bool IsExport { get; set; }
        public string VATCategoryCode { get; set; } // Standard, Zero, Exempt
        public string TaxInvoiceNumber { get; set; }
        public DateTime? TaxInvoiceDate { get; set; }
        public bool IsTaxInvoice { get; set; }
        public string SARSComplianceNotes { get; set; }

        // VAT breakdown for detailed reporting
        public decimal ZeroRatedAmount { get; set; }
        public decimal ExemptAmount { get; set; }
        public decimal StandardRatedAmount { get; set; }

        // For input tax claims
        public bool IsVATInclusive { get; set; } = true;
        public string SupplierVATNumber { get; set; } // For reverse charge mechanism
    }

    // Quotation Line Items
    public class QuotationItem
    {
        public Guid Id { get; set; }
        public Guid QuotationId { get; set; }
        public int LineNumber { get; set; }
        public string ItemCode { get; set; }
        public string Description { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal DiscountPercentage { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal LineTotal { get; set; }

        // Navigation properties
        public virtual Quotation Quotation { get; set; }
    }

    public class SalesPerformance
    {
        public Guid Id { get; set; }
        public Guid EmployeeId { get; set; }
        public string Period { get; set; } // "2024-Q1"
        public int OpportunitiesCreated { get; set; }
        public int DealsWon { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal ConversionRate { get; set; }
    }
}
