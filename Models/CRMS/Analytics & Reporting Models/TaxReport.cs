using Sybil_MargretERP.Models.CRMS.Core_Customer_Models;

namespace Sybil_MargretERP.Models.CRMS.Analytics___Reporting_Models
{
    // SARS-Compliant Reporting
    public class TaxReport
    {
        public Guid Id { get; set; }
        public string ReportType { get; set; } // VAT, IncomeTax, PAYE
        public string TaxPeriod { get; set; } // YYYY-MM
        public DateTime GeneratedDate { get; set; }
        public string GeneratedBy { get; set; }
        public string ReportData { get; set; } // JSON or XML data
        public bool IsSubmitted { get; set; }
        public DateTime? SubmittedDate { get; set; }


        public string DeclarationType { get; set; } // VAT201, VAT201E, VAT201A
        public decimal VATRate { get; set; } = 15.00m;
        public decimal TotalSales { get; set; }
        public decimal OutputVAT { get; set; }
        public decimal ZeroRatedSales { get; set; }
        public decimal ExemptSales { get; set; }
        public decimal ExportSales { get; set; }
        public decimal TotalPurchases { get; set; }
        public decimal InputVAT { get; set; }
        public decimal NetVAT { get; set; }
        public int TransactionCount { get; set; }
        public int PurchaseCount { get; set; }
        public DateTime SubmissionDeadline { get; set; }
        public string SARSReference { get; set; }
        public string SARSSubmissionNumber { get; set; }
        public string SubmissionStatus { get; set; } // Draft, Submitted, Processed, Rejected
        public string RejectionReason { get; set; }

        // Navigation properties
        public virtual ICollection<TaxCertificate> TaxCertificates { get; set; }
    }

    // Tax Certificate Generation
    public class TaxCertificate
    {
        public Guid Id { get; set; }
        public Guid? TaxReportId { get; set; }
        public Guid CustomerId { get; set; }
        public string CertificateType { get; set; }
        public string CertificateNumber { get; set; }
        public DateTime IssueDate { get; set; }
        public string CertificateData { get; set; }
        public bool IsEmailed { get; set; }
        public DateTime? EmailedAt { get; set; }

        // NEW SARS-COMPLIANT PROPERTIES
        public string TaxPeriod { get; set; }
        public string TaxReferenceNumber { get; set; }
        public string VATNumber { get; set; }
        public string BusinessAddress { get; set; }
        public bool IsSARSCompliant { get; set; } = true;
        public string SARSRequirementsMet { get; set; } // JSON array of requirements
        public string LegalDisclaimer { get; set; }

        // Navigation properties
        public virtual TaxReport TaxReport { get; set; }
        public virtual Customer Customer { get; set; }
    }
}
