using Sybil_MargretERP.Models.CRMS.Core_Customer_Models;
using Sybil_MargretERP.Models.HRMS;

namespace Sybil_MargretERP.Models.CRMS.Marketing_Automation_Models
{
    public enum CampaignType
    {
        Email,
        SocialMedia,
        Webinar,
        Event,
        DirectMail,
        DigitalAdvertising
    }

    public enum CampaignStatus
    {
        Planning,
        Active,
        Completed,
        Cancelled
    }

    public enum EmailCampaignStatus
    {
        Draft,
        Scheduled,
        Sending,
        Sent,
        Cancelled
    }

    // Campaign Management
    public class Campaign
    {
        public Guid Id { get; set; }
        public string CampaignName { get; set; }
        public CampaignType CampaignType { get; set; }
        public CampaignStatus Status { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public decimal BudgetAmount { get; set; }
        public string Currency { get; set; } = "ZAR";
        public string TargetAudience { get; set; }
        public string CampaignGoal { get; set; }
        public Guid? AssignedTo { get; set; } // Employee ID

        // Audit fields
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? ModifiedAt { get; set; }
        public string ModifiedBy { get; set; }

        // Navigation properties
        public virtual Employee AssignedToEmployee { get; set; } // ADD THIS
        public virtual ICollection<EmailCampaign> EmailCampaigns { get; set; }
        public virtual ICollection<CampaignChannel> CampaignChannels { get; set; }
    }

    // Campaign Channel (Junction table for multi-channel campaigns)
    public class CampaignChannel
    {
        public Guid Id { get; set; }
        public Guid CampaignId { get; set; }
        public string ChannelType { get; set; }
        public string ChannelDetails { get; set; }
        public decimal BudgetAllocation { get; set; }

        // Navigation properties
        public virtual Campaign Campaign { get; set; }
    }

    // Email Template Management
    public class EmailTemplate
    {
        public Guid Id { get; set; }
        public string TemplateName { get; set; }
        public string Subject { get; set; }
        public string BodyContent { get; set; }
        public bool IsHtml { get; set; }
        public string Category { get; set; }
        public bool IsActive { get; set; }

        // Audit fields
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }

        // Navigation properties
        public virtual ICollection<EmailCampaign> EmailCampaigns { get; set; }
    }

    // POPIA Compliant Email Marketing
    public class EmailCampaign
    {
        public Guid Id { get; set; }
        public Guid CampaignId { get; set; }
        public Guid? TemplateId { get; set; }
        public string EmailSubject { get; set; }
        public string SenderName { get; set; }
        public string SenderEmail { get; set; }
        public DateTime? ScheduledTime { get; set; }
        public EmailCampaignStatus Status { get; set; }
        public int TotalRecipients { get; set; }
        public int DeliveredCount { get; set; }
        public int OpenedCount { get; set; }

        // Audit fields
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }

        public DateTime? ModifiedAt { get; set; } // ADD THIS
        public string ModifiedBy { get; set; } // ADD THIS

        // Navigation properties
        public virtual Campaign Campaign { get; set; }
        public virtual EmailTemplate Template { get; set; }
        public virtual ICollection<EmailRecipient> EmailRecipients { get; set; }
    }

    // Email Recipient with POPIA Compliance
    public class EmailRecipient
    {
        public Guid Id { get; set; }
        public Guid EmailCampaignId { get; set; }
        public Guid CustomerContactId { get; set; }
        public string EmailAddress { get; set; }
        public DateTime? SentAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public DateTime? OpenedAt { get; set; }
        public bool? Bounced { get; set; }
        public DateTime? UnsubscribedAt { get; set; }

        // Navigation properties
        public virtual EmailCampaign EmailCampaign { get; set; }
        public virtual CustomerContact CustomerContact { get; set; }
    }

    public class CampaignPerformance
    {
        public Guid Id { get; set; }
        public Guid CampaignId { get; set; }
        public int LeadsGenerated { get; set; }
        public int Conversions { get; set; }
        public decimal ROI { get; set; }
        public decimal CustomerAcquisitionCost { get; set; }
    }
}
