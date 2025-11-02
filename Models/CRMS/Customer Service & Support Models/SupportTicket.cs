using Sybil_MargretERP.Models.CRMS.Core_Customer_Models;
using Sybil_MargretERP.Models.HRMS;

namespace Sybil_MargretERP.Models.CRMS.Customer_Service___Support_Models
{
    public enum TicketType
    {
        Technical,
        Billing,
        Sales,
        General,
        Complaint,
        FeatureRequest
    }

    public enum TPriority
    {
        Low,
        Medium,
        High,
        Critical
    }

    public enum TicketStatus
    {
        New,
        InProgress,
        OnHold,
        Resolved,
        Closed,
        Reopened
    }

    // Support Ticket System with SA SLA
    public class SupportTicket
    {
        public Guid Id { get; set; }
        public string TicketNumber { get; set; }
        public Guid CustomerId { get; set; }
        public string Subject { get; set; }
        public string Description { get; set; }
        public TicketType TicketType { get; set; }
        public TPriority Priority { get; set; }
        public TicketStatus Status { get; set; }
        public Guid? AssignedTo { get; set; } // Employee ID
        public DateTime? FirstResponseDue { get; set; }
        public DateTime? ResolutionDue { get; set; }
        public DateTime? FirstResponseAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public short? SatisfactionRating { get; set; }

        // Audit fields - ADD THE MISSING FIELDS
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? ModifiedAt { get; set; } // ADD THIS
        public string ModifiedBy { get; set; } // ADD THIS

        // Navigation properties
        public virtual Customer Customer { get; set; }
        public virtual Employee AssignedToEmployee { get; set; } // ADD THIS NAVIGATION PROPERTY
        public virtual ICollection<TicketActivity> TicketActivities { get; set; }
    }

    // Ticket Activity Tracking
    public class TicketActivity
    {
        public Guid Id { get; set; }
        public Guid SupportTicketId { get; set; }
        public string ActivityType { get; set; } // Call, Email, Note, StatusChange
        public string Description { get; set; }
        public Guid PerformedBy { get; set; } // Should be string to match GetCurrentUserId()
        public DateTime PerformedAt { get; set; }

        // Navigation properties
        public virtual SupportTicket SupportTicket { get; set; }
        public virtual Employee PerformedByEmployee { get; set; } // Navigation property
    }

    public enum ArticleStatus
    {
        Draft,
        Published,
        Archived
    }

    // Knowledge Base for SA Market
    public class KnowledgeBaseArticle
    {
        public Guid Id { get; set; }
        public string ArticleNumber { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public Guid? CategoryId { get; set; }
        public ArticleStatus Status { get; set; }
        public int ViewCount { get; set; }
        public DateTime? PublishedDate { get; set; }
        public Guid AuthorId { get; set; } // Changed from string to Guid
        public string[] Tags { get; set; }

        // Audit fields
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? ModifiedAt { get; set; }
        public string ModifiedBy { get; set; }

        // Navigation properties
        public virtual KbCategory Category { get; set; }
        public virtual Employee AuthorEmployee { get; set; }
    }

    // Knowledge Base Category
    public class KbCategory
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public Guid? ParentCategoryId { get; set; }
        public int DisplayOrder { get; set; }

        // Navigation properties
        public virtual ICollection<KnowledgeBaseArticle> KnowledgeBaseArticles { get; set; }
        public virtual KbCategory ParentCategory { get; set; }
        public virtual ICollection<KbCategory> ChildCategories { get; set; }
    }
}
