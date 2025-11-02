using Sybil_MargretERP.Models.CRMS.Customer_Service___Support_Models;
using Sybil_MargretERP.Models.CRMS.Marketing_Automation_Models;
using Sybil_MargretERP.Models.CRMS.POPIA_Compliance_Models;
using Sybil_MargretERP.Models.CRMS.Sales_Pipeline_Models;

namespace Sybil_MargretERP.Models.CRMS.Core_Customer_Models
{
    // Enums for CRM System
    public enum CustomerType
    {
        Individual,
        Company,
        NonProfit,
        Government
    }

    public enum CustomerStatus
    {
        Lead,
        Prospect,
        Active,
        Inactive,
        Suspended,
        Blacklisted
    }

    public enum CustomerTier
    {
        Standard,
        Premium,
        Enterprise,
        Strategic
    }

    public enum SAProvince
    {
        Gauteng,
        WesternCape,
        KwaZuluNatal,
        EasternCape,
        Limpopo,
        Mpumalanga,
        NorthWest,
        FreeState,
        NorthernCape
    }

    public enum SAIndustry
    {
        Mining,
        Manufacturing,
        Agriculture,
        Tourism,
        FinancialServices,
        Retail,
        Construction,
        Healthcare,
        Education,
        ICT,
        Transport,
        Energy,
        Other
    }

    public enum PaymentTerms
    {
        DueOnReceipt,
        Net7,
        Net15,
        Net30,
        Net45,
        Net60,
        EndOfMonth,
        CashOnDelivery,
        FiftyFifty,
        Other
    }

    public enum Salutation
    {
        Mr,
        Mrs,
        Ms,
        Dr,
        Prof
    }

    public enum DecisionMakerLevel
    {
        Influencer,
        Recommender,
        DecisionMaker,
        BudgetHolder,
        Executive
    }

    public enum ContactMethod
    {
        Email,
        Phone,
        SMS,
        WhatsApp,
        InPerson
    }

    public enum AddressType
    {
        Physical,
        Postal,
        Billing,
        Shipping
    }

    // Customer Master Model
    public class Customer
    {
        public Guid Id { get; set; }
        public string CustomerNumber { get; set; }
        public string CustomerName { get; set; }
        public CustomerType CustomerType { get; set; }
        public CustomerStatus Status { get; set; }
        public string Industry { get; set; }
        public string Email { get; set; }
        public string BusinessSegment { get; set; }
        public CustomerTier CustomerTier { get; set; }
        public string TaxNumber { get; set; }
        public string VatNumber { get; set; }
        public decimal CreditLimit { get; set; }
        public PaymentTerms PaymentTerms { get; set; }
        public string Source { get; set; }
        public Guid? AssignedTo { get; set; } // Employee ID

        // Audit fields
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? ModifiedAt { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime? DeletedAt { get; set; }


        // NEW SARS-COMPLIANT PROPERTIES
        public string RegistrationNumber { get; set; } // Company Registration Number
        public string BusinessType { get; set; } // Sole Proprietor, Partnership, Company, Trust
        public DateTime? TaxRegistrationDate { get; set; }
        public string TaxStatus { get; set; } // Compliant, Non-Compliant, In-Process
        public DateTime? LastTaxComplianceCheck { get; set; }
        public bool IsTaxCompliant { get; set; }
        public string SARSComplianceNotes { get; set; }

        // VAT-specific properties
        public string VATCategory { get; set; } // Vendor, Non-Vendor, Micro
        public DateTime? VATRegistrationDate { get; set; }
        public string VATRegistrationType { get; set; } // Voluntary, Compulsory
        public decimal VATThreshold { get; set; }
        public bool IsVATRegistered { get; set; }

        // Contact details for SARS correspondence
        public string SARSContactPerson { get; set; }
        public string SARSContactEmail { get; set; }
        public string SARSContactPhone { get; set; }

        // Navigation properties
        public virtual ICollection<CustomerContact> CustomerContacts { get; set; }
        public virtual ICollection<CustomerAddress> CustomerAddresses { get; set; }
        public virtual ICollection<Quotation> Quotations { get; set; }
        public virtual ICollection<SupportTicket> SupportTickets { get; set; }
        public virtual ICollection<CustomerConsent> CustomerConsents { get; set; }
        public string Phone { get; internal set; }
    }

    // Customer Contact Management
    public class CustomerContact
    {
        public Guid Id { get; set; }
        public Guid CustomerId { get; set; }
        public Salutation Salutation { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string JobTitle { get; set; }
        public string Department { get; set; }
        public string Email { get; set; }
        public string MobilePhone { get; set; }
        public string WorkPhone { get; set; }
        public bool IsPrimaryContact { get; set; }
        public DecisionMakerLevel DecisionMakerLevel { get; set; }
        public ContactMethod PreferredContactMethod { get; set; }
        public bool MarketingCommunicationsOptIn { get; set; }

        // Audit fields
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }

        // Navigation properties
        public virtual Customer Customer { get; set; }
        public virtual ICollection<EmailRecipient> EmailRecipients { get; set; }
        public virtual ICollection<OpportunityContactRole> OpportunityContactRoles { get; set; }
    }

    // South African Address Management
    public class CustomerAddress
    {
        public Guid Id { get; set; }
        public Guid CustomerId { get; set; }
        public AddressType AddressType { get; set; }
        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }
        public string City { get; set; }
        public string Province { get; set; }
        public string PostalCode { get; set; }
        public string Country { get; set; } = "South Africa";
        public bool IsPrimary { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }

        // Audit fields
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }

        // Navigation properties
        public virtual Customer Customer { get; set; }
    }
}
