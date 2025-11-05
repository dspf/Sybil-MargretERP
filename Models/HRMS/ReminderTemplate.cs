namespace Sybil_MargretERP.Models.HRMS
{
    #region Reminder and Automation Models
    public class ReminderTemplate
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public Guid CategoryId { get; set; }
        public TriggerType TriggerType { get; set; }
        public string TriggerConditions { get; set; } // JSON
        public string RecurrencePattern { get; set; } // JSON
        public Priority Priority { get; set; }
        public ReminderChannel[] DeliveryChannels { get; set; }
        public string RetryConfiguration { get; set; } // JSON
        public string EscalationPolicy { get; set; } // JSON
        public bool IsActive { get; set; } = true;

        // Navigation
        public ReminderCategory Category { get; set; }
        public ICollection<AutomatedReminder> AutomatedReminders { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public class ReminderCategory
    {
        public Guid Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsConfidential { get; set; }
        public bool IsActive { get; set; }

        // Navigation
        public ICollection<ReminderTemplate> ReminderTemplates { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
    }

    public class AutomatedReminder
    {
        public Guid Id { get; set; }
        public Guid TemplateId { get; set; }
        public string RelatedEntityType { get; set; }
        public Guid RelatedEntityId { get; set; }
        public DateTime ScheduledFor { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public DeliveryStatus DeliveryStatus { get; set; }
        public DateTime? AcknowledgementAt { get; set; }
        public string WebhookUrl { get; set; }
        public string Payload { get; set; } // JSON
        public short RetryCount { get; set; }

        // Navigation
        public ReminderTemplate Template { get; set; }
        public ICollection<NotificationDeliveryLog> DeliveryLogs { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime ModifiedAt { get; set; }
        public Guid ModifiedBy { get; set; }
        public string EntityType { get; internal set; }
        public Guid EntityId { get; internal set; }
        public Guid RecipientId { get; internal set; }
        public DateTime ScheduledAt { get; internal set; }
        public Guid TargetEntityId { get; internal set; }
        public string TargetEntityType { get; internal set; }
        public string Status { get; internal set; }
    }

    public class NotificationDeliveryLog
    {
        public Guid Id { get; set; }
        public Guid ReminderId { get; set; }
        public ReminderChannel Channel { get; set; }
        public string RecipientIdentifier { get; set; }
        public DeliveryStatus Status { get; set; }
        public string StatusMessage { get; set; }
        public string Metadata { get; set; } // JSON
        public string UserAgent { get; set; }
        public DateTime SentAt { get; set; }

        // Navigation
        public AutomatedReminder Reminder { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
    }

    public enum TriggerType
    {
        TimeBased,
        EventBased,
        Hybrid
    }

    public enum ReminderChannel
    {
        Email,
        SMS,
        Push,
        Webhook,
        InApp
    }

    public enum DeliveryStatus
    {
        Scheduled,
        Sent,
        Failed,
        Cancelled,
        Acknowledged
    }
    #endregion
}
