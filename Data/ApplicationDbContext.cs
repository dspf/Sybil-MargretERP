using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Sybil_MargretERP.Controllers.ATS.Offer_Readiness;
using Sybil_MargretERP.Controllers.HRMS.Payroll;
using Sybil_MargretERP.Controllers.HRMS.Payroll_Tax_and_Reports;
using Sybil_MargretERP.Models;
using Sybil_MargretERP.Models.ATS.Candidate_Pipeline;
using Sybil_MargretERP.Models.Books.FileManagement;
using Sybil_MargretERP.Models.CRMS.Analytics___Reporting_Models;
using Sybil_MargretERP.Models.CRMS.Core_Customer_Models;
using Sybil_MargretERP.Models.CRMS.Customer_Service___Support_Models;
using Sybil_MargretERP.Models.CRMS.Marketing_Automation_Models;
using Sybil_MargretERP.Models.CRMS.POPIA_Compliance_Models;
using Sybil_MargretERP.Models.CRMS.Sales_Pipeline_Models;
using Sybil_MargretERP.Models.HRMS;
using System.Security.Cryptography.Xml;
using System.Xml.Linq;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using FileShare = Sybil_MargretERP.Models.Books.FileManagement.FileShare;
using Location = Sybil_MargretERP.Models.HRMS.Location;

namespace Sybil_MargretERP.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Existing Identity and System Tables
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<UserSystemAccess> UserSystemAccesses { get; set; }

        // Candidate Pipeline Tables - Workforce Planning
        public DbSet<StaffingPlan> StaffingPlans { get; set; }
        public DbSet<StaffingPlanDetail> StaffingPlanDetails { get; set; }
        public DbSet<JobRequisition> JobRequisitions { get; set; }
        public DbSet<JobOpening> JobOpenings { get; set; }

        // Candidate Pipeline Tables - Candidate Intake
        public DbSet<JobApplicant> JobApplicants { get; set; }
        public DbSet<InterviewRound> InterviewRounds { get; set; }

        // Candidate Pipeline Tables - Interview Management
        public DbSet<Interview> Interviews { get; set; }
        public DbSet<InterviewDetail> InterviewDetails { get; set; }
        public DbSet<InterviewFeedback> InterviewFeedbacks { get; set; }
        public DbSet<SkillAssessment> SkillAssessments { get; set; }

        // Candidate Pipeline Tables - Conversion
        public DbSet<JobOffer> JobOffers { get; set; }
        public DbSet<EmployeeConversion> EmployeeConversions { get; set; }

        // Offer Readiness Tables - Add these new entities
        public DbSet<OfferReadinessAudit> OfferReadinessAudits { get; set; }
        public DbSet<CompensationValidationResult> CompensationValidationResults { get; set; }
        public DbSet<CompensationEscalation> CompensationEscalations { get; set; }
        public DbSet<OfferApproval> OfferApprovals { get; set; }
        public DbSet<OfferDistribution> OfferDistributions { get; set; }
        public DbSet<OfferResponse> OfferResponses { get; set; }
        public DbSet<OfferComplianceUpdate> OfferComplianceUpdates { get; set; }

        // Add to your existing ApplicationDbContext class

        // Core HR
        public DbSet<Employee> Employees { get; set; }
        public DbSet<EmployeeProfile> EmployeeProfiles { get; set; }
        public DbSet<EmergencyContact> EmergencyContacts { get; set; }
        public DbSet<EmployeeDocument> EmployeeDocuments { get; set; }
        public DbSet<DocumentType> DocumentTypes { get; set; }

        // Talent & Capability
        public DbSet<SkillMaster> SkillMasters { get; set; }
        public DbSet<EmployeeSkill> EmployeeSkills { get; set; }
        public DbSet<EmployeeEducation> EmployeeEducations { get; set; }

        // Organization Structure
        public DbSet<Company> Companies { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Designation> Designations { get; set; }
        public DbSet<DepartmentDesignation> DepartmentDesignations { get; set; }
        public DbSet<JobFamily> JobFamilies { get; set; }
        public DbSet<CareerLevel> CareerLevels { get; set; }
        public DbSet<ReportingManager> ReportingManagers { get; set; }

        // Onboarding
        public DbSet<OnboardingTemplate> OnboardingTemplates { get; set; }
        public DbSet<OnboardingTask> OnboardingTasks { get; set; }
        public DbSet<EmployeeOnboarding> EmployeeOnboardings { get; set; }
        public DbSet<OnboardingTaskStatus> OnboardingTaskStatuses { get; set; }

        // Mobility
        public DbSet<Promotion> Promotions { get; set; }
        public DbSet<Transfer> Transfers { get; set; }
        public DbSet<AccountingEntry> AccountingEntries { get; set; }
        public DbSet<Models.HRMS.Location> Locations { get; set; }

        // Expense Management
        public DbSet<ExpenseClaim> ExpenseClaims { get; set; }
        public DbSet<ExpenseItem> ExpenseItems { get; set; }
        public DbSet<ClaimCategory> ClaimCategories { get; set; }
        public DbSet<ApprovalWorkflow> ApprovalWorkflows { get; set; }
        public DbSet<ApprovalLevel> ApprovalLevels { get; set; }
        public DbSet<ApprovalInstance> ApprovalInstances { get; set; }
        public DbSet<AdvanceRequest> AdvanceRequests { get; set; }
        public DbSet<AdvanceSettlement> AdvanceSettlements { get; set; }
        public DbSet<TaxCalculation> TaxCalculations { get; set; }
        public DbSet<MileageRate> MileageRates { get; set; }
        public DbSet<PerDiemRate> PerDiemRates { get; set; }

        // Leave Management
        public DbSet<LeaveType> LeaveTypes { get; set; }
        public DbSet<LeavePolicy> LeavePolicies { get; set; }
        public DbSet<LeaveAllocation> LeaveAllocations { get; set; }
        public DbSet<LeaveBalance> LeaveBalances { get; set; }
        public DbSet<LeaveApplication> LeaveApplications { get; set; }
        public DbSet<LeaveCalendar> LeaveCalendars { get; set; }
        public DbSet<BlockPeriod> BlockPeriods { get; set; }
        public DbSet<HolidayList> HolidayLists { get; set; }
        public DbSet<HolidayEntry> HolidayEntries { get; set; }

        // Exit Management
        public DbSet<Grievance> Grievances { get; set; }
        public DbSet<GrievanceCategory> GrievanceCategories { get; set; }
        public DbSet<EmployeeResignation> EmployeeResignations { get; set; }
        public DbSet<ResignationType> ResignationTypes { get; set; }
        public DbSet<ExitInterview> ExitInterviews { get; set; }
        public DbSet<QuestionnaireTemplate> QuestionnaireTemplates { get; set; }
        public DbSet<FnfCalculation> FnfCalculations { get; set; }

        // Reminder & Automation
        public DbSet<ReminderTemplate> ReminderTemplates { get; set; }
        public DbSet<ReminderCategory> ReminderCategories { get; set; }
        public DbSet<AutomatedReminder> AutomatedReminders { get; set; }
        public DbSet<NotificationDeliveryLog> NotificationDeliveryLogs { get; set; }

        // Supporting Models
        public DbSet<EmployeeBankDetail> EmployeeBankDetails { get; set; }
        // Payroll Tax and Reports
        public DbSet<PayrollTaxExport> PayrollTaxExports { get; set; }


        // CRM Management System DbSets
        public DbSet<Customer> Customers { get; set; }
        public DbSet<CustomerContact> CustomerContacts { get; set; }
        public DbSet<CustomerAddress> CustomerAddresses { get; set; }
        public DbSet<CustomerConsent> CustomerConsents { get; set; }
        public DbSet<DataRetentionPolicy> DataRetentionPolicies { get; set; }
        public DbSet<ComplianceAudit> ComplianceAudits { get; set; }

        // Sales Pipeline
        public DbSet<OpportunityContactRole> OpportunityContactRoles { get; set; }
        public DbSet<Quotation> Quotations { get; set; }
        public DbSet<QuotationItem> QuotationItems { get; set; }

        // Marketing Automation
        public DbSet<Campaign> Campaigns { get; set; }
        public DbSet<CampaignChannel> CampaignChannels { get; set; }
        public DbSet<EmailTemplate> EmailTemplates { get; set; }
        public DbSet<EmailCampaign> EmailCampaigns { get; set; }
        public DbSet<EmailRecipient> EmailRecipients { get; set; }

        // Customer Service & Support
        public DbSet<SupportTicket> SupportTickets { get; set; }
        public DbSet<TicketActivity> TicketActivities { get; set; }
        public DbSet<KnowledgeBaseArticle> KnowledgeBaseArticles { get; set; }
        public DbSet<KbCategory> KbCategories { get; set; }

        // Analytics & Reporting
        public DbSet<TaxReport> TaxReports { get; set; }
        public DbSet<TaxCertificate> TaxCertificates { get; set; }

        // File Management System
        public DbSet<DriveFile> DriveFiles { get; set; }
        public DbSet<DriveFolder> DriveFolders { get; set; }
        public DbSet<FileShare> FileShares { get; set; }
        public DbSet<FileVersion> FileVersions { get; set; }
        public DbSet<FileActivityLog> FileActivityLogs { get; set; }
        public DbSet<FileComment> FileComments { get; set; }
        public DbSet<DocumentSession> DocumentSessions { get; set; }
        public DbSet<SessionParticipant> SessionParticipants { get; set; }
        public DbSet<UserStorage> UserStorages { get; set; }
        public DbSet<StoragePool> StoragePools { get; set; }
        public DbSet<FileUploadSession> FileUploadSessions { get; set; }
        public DbSet<UploadChunk> UploadChunks { get; set; }




        #region
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure existing Identity relationships
            ConfigureIdentityRelationships(builder);

            // Configure Candidate Pipeline relationships
            ConfigureCandidatePipelineRelationships(builder);

            // Configure Offer Readiness relationships
            ConfigureOfferReadinessRelationships(builder);

            ConfigureFileManagementRelationships(builder);

            // Configure HR Module relationships - ADD THESE MISSING CALLS
            ConfigureCoreEmployeeRelationships(builder);
            ConfigureTalentCapabilityRelationships(builder);
            ConfigureOrganizationStructureRelationships(builder);
            ConfigureOnboardingRelationships(builder);
            ConfigureMobilityRelationships(builder);
            ConfigureExpenseManagementRelationships(builder);
            ConfigureLeaveManagementRelationships(builder);
            ConfigureExitManagementRelationships(builder);
            ConfigureReminderAutomationRelationships(builder);
            ConfigureSafeDeleteBehaviors(builder);
            ConfigureCRMManagementRelationships(builder);
            // PayrollTaxExport configuration
            builder.Entity<PayrollTaxExport>()
                .HasIndex(pte => new { pte.ExportType, pte.TaxPeriod })
                .IsUnique();

            builder.Entity<PayrollTaxExport>()
                .Property(pte => pte.Data)
                .HasColumnType("nvarchar(max)");

            // Seed initial data
            SeedData(builder);
        }


        private void ConfigureCRMManagementRelationships(ModelBuilder builder)
        {
            #region Core Customer Relationships

            // Customer -> CustomerContact (One-to-Many)
            builder.Entity<CustomerContact>()
                .HasOne(cc => cc.Customer)
                .WithMany(c => c.CustomerContacts)
                .HasForeignKey(cc => cc.CustomerId)
                .OnDelete(DeleteBehavior.Cascade);

            // Customer -> CustomerAddress (One-to-Many)
            builder.Entity<CustomerAddress>()
                .HasOne(ca => ca.Customer)
                .WithMany(c => c.CustomerAddresses)
                .HasForeignKey(ca => ca.CustomerId)
                .OnDelete(DeleteBehavior.Cascade);

            // Customer -> CustomerConsent (One-to-Many)
            builder.Entity<CustomerConsent>()
                .HasOne(cc => cc.Customer)
                .WithMany(c => c.CustomerConsents)
                .HasForeignKey(cc => cc.CustomerId)
                .OnDelete(DeleteBehavior.Cascade);

            // Customer -> Opportunity (One-to-Many)
          

            // Customer -> Quotation (One-to-Many)
            builder.Entity<Quotation>()
                .HasOne(q => q.Customer)
                .WithMany(c => c.Quotations)
                .HasForeignKey(q => q.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Customer -> SupportTicket (One-to-Many)
            builder.Entity<SupportTicket>()
                .HasOne(st => st.Customer)
                .WithMany(c => c.SupportTickets)
                .HasForeignKey(st => st.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            #endregion

            #region Sales Pipeline Relationships

           

            // CustomerContact -> OpportunityContactRole (One-to-Many)
            builder.Entity<OpportunityContactRole>()
                .HasOne(ocr => ocr.CustomerContact)
                .WithMany(cc => cc.OpportunityContactRoles)
                .HasForeignKey(ocr => ocr.CustomerContactId)
                .OnDelete(DeleteBehavior.Restrict);

            // Opportunity -> Quotation (One-to-Many)
           

            // Quotation -> QuotationItem (One-to-Many)
            builder.Entity<QuotationItem>()
                .HasOne(qi => qi.Quotation)
                .WithMany(q => q.QuotationItems)
                .HasForeignKey(qi => qi.QuotationId)
                .OnDelete(DeleteBehavior.Cascade);

            #endregion

            #region Marketing Automation Relationships

            // Campaign -> EmailCampaign (One-to-Many)
            builder.Entity<EmailCampaign>()
                .HasOne(ec => ec.Campaign)
                .WithMany(c => c.EmailCampaigns)
                .HasForeignKey(ec => ec.CampaignId)
                .OnDelete(DeleteBehavior.Restrict);

            // Campaign -> CampaignChannel (One-to-Many)
            builder.Entity<CampaignChannel>()
                .HasOne(cc => cc.Campaign)
                .WithMany(c => c.CampaignChannels)
                .HasForeignKey(cc => cc.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);

            // EmailTemplate -> EmailCampaign (One-to-Many)
            builder.Entity<EmailCampaign>()
                .HasOne(ec => ec.Template)
                .WithMany(et => et.EmailCampaigns)
                .HasForeignKey(ec => ec.TemplateId)
                .OnDelete(DeleteBehavior.SetNull);

            // EmailCampaign -> EmailRecipient (One-to-Many)
            builder.Entity<EmailRecipient>()
                .HasOne(er => er.EmailCampaign)
                .WithMany(ec => ec.EmailRecipients)
                .HasForeignKey(er => er.EmailCampaignId)
                .OnDelete(DeleteBehavior.Cascade);

            // CustomerContact -> EmailRecipient (One-to-Many)
            builder.Entity<EmailRecipient>()
                .HasOne(er => er.CustomerContact)
                .WithMany(cc => cc.EmailRecipients)
                .HasForeignKey(er => er.CustomerContactId)
                .OnDelete(DeleteBehavior.Restrict);

            #endregion

            #region Customer Service Relationships

            // SupportTicket -> TicketActivity (One-to-Many)
            builder.Entity<TicketActivity>()
                .HasOne(ta => ta.SupportTicket)
                .WithMany(st => st.TicketActivities)
                .HasForeignKey(ta => ta.SupportTicketId)
                .OnDelete(DeleteBehavior.Cascade);

            // KbCategory -> KnowledgeBaseArticle (One-to-Many)
            builder.Entity<KnowledgeBaseArticle>()
                .HasOne(kba => kba.Category)
                .WithMany(kbc => kbc.KnowledgeBaseArticles)
                .HasForeignKey(kba => kba.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            // KbCategory self-referencing (Parent-Child categories)
            builder.Entity<KbCategory>()
                .HasOne(kbc => kbc.ParentCategory)
                .WithMany(kbc => kbc.ChildCategories)
                .HasForeignKey(kbc => kbc.ParentCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            #endregion

            #region Analytics & Reporting Relationships

            // TaxReport -> TaxCertificate (One-to-Many)
            builder.Entity<TaxCertificate>()
                .HasOne(tc => tc.TaxReport)
                .WithMany(tr => tr.TaxCertificates)
                .HasForeignKey(tc => tc.TaxReportId)
                .OnDelete(DeleteBehavior.SetNull);

            // Customer -> TaxCertificate (One-to-Many)
            builder.Entity<TaxCertificate>()
                .HasOne(tc => tc.Customer)
                .WithMany()
                .HasForeignKey(tc => tc.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            #endregion

            #region Employee Assignments (Integration with HRMS)

            // Employee -> Customer (AssignedTo)
            builder.Entity<Customer>()
                .HasOne<Employee>()
                .WithMany()
                .HasForeignKey(c => c.AssignedTo)
                .OnDelete(DeleteBehavior.SetNull); // OK - AssignedTo is Guid? (nullable)

          // OK - AssignedTo is Guid? (nullable)

            // Employee -> Campaign (AssignedTo)
            builder.Entity<Campaign>()
                .HasOne<Employee>()
                .WithMany()
                .HasForeignKey(c => c.AssignedTo)
                .OnDelete(DeleteBehavior.SetNull); // OK - AssignedTo is Guid? (nullable)

            // Employee -> SupportTicket (AssignedTo)
            builder.Entity<SupportTicket>()
                .HasOne<Employee>()
                .WithMany()
                .HasForeignKey(st => st.AssignedTo)
                .OnDelete(DeleteBehavior.SetNull); // OK - AssignedTo is Guid? (nullable)

            // Employee -> KnowledgeBaseArticle (Author)
            builder.Entity<KnowledgeBaseArticle>()
                .HasOne(kba => kba.AuthorEmployee) // Use navigation property
                .WithMany()
                .HasForeignKey(kba => kba.AuthorId)
                .OnDelete(DeleteBehavior.Restrict); // CHANGED: AuthorId is Guid (non-nullable)

            // Employee -> TicketActivity (PerformedBy)
            builder.Entity<TicketActivity>()
                .HasOne(ta => ta.PerformedByEmployee) // Use navigation property
                .WithMany()
                .HasForeignKey(ta => ta.PerformedBy)
                .OnDelete(DeleteBehavior.Restrict); // CHANGED: PerformedBy is Guid (non-nullable)

            #endregion

            #region Enum Conversions

            // Configure enum conversions for SQL Server
            builder.Entity<Customer>()
                .Property(c => c.CustomerType)
                .HasConversion<string>();

            builder.Entity<Customer>()
                .Property(c => c.Status)
                .HasConversion<string>();

            builder.Entity<Customer>()
                .Property(c => c.CustomerTier)
                .HasConversion<string>();

            builder.Entity<Customer>()
                .Property(c => c.PaymentTerms)
                .HasConversion<string>();

            builder.Entity<CustomerContact>()
                .Property(cc => cc.Salutation)
                .HasConversion<string>();

            builder.Entity<CustomerContact>()
                .Property(cc => cc.DecisionMakerLevel)
                .HasConversion<string>();

            builder.Entity<CustomerContact>()
                .Property(cc => cc.PreferredContactMethod)
                .HasConversion<string>();

            builder.Entity<CustomerAddress>()
                .Property(ca => ca.AddressType)
                .HasConversion<string>();

            builder.Entity<Quotation>()
                .Property(q => q.Status)
                .HasConversion<string>();

            builder.Entity<Campaign>()
                .Property(c => c.CampaignType)
                .HasConversion<string>();

            builder.Entity<Campaign>()
                .Property(c => c.Status)
                .HasConversion<string>();

            builder.Entity<EmailCampaign>()
                .Property(ec => ec.Status)
                .HasConversion<string>();

            builder.Entity<SupportTicket>()
                .Property(st => st.TicketType)
                .HasConversion<string>();

            builder.Entity<SupportTicket>()
                .Property(st => st.Priority)
                .HasConversion<string>();

            builder.Entity<SupportTicket>()
                .Property(st => st.Status)
                .HasConversion<string>();

            builder.Entity<KnowledgeBaseArticle>()
                .Property(kba => kba.Status)
                .HasConversion<string>();

            #endregion

            #region Indexes and Constraints

            // Customer indexes
            builder.Entity<Customer>()
                .HasIndex(c => c.CustomerNumber)
                .IsUnique();

            builder.Entity<Customer>()
                .HasIndex(c => c.CustomerName);

            builder.Entity<Customer>()
                .HasIndex(c => c.Status);

            builder.Entity<Customer>()
                .HasIndex(c => c.CustomerTier);

            // CustomerContact indexes
            builder.Entity<CustomerContact>()
                .HasIndex(cc => cc.Email);

            builder.Entity<CustomerContact>()
                .HasIndex(cc => cc.CustomerId);

           

            // Quotation indexes
            builder.Entity<Quotation>()
                .HasIndex(q => q.QuotationNumber)
                .IsUnique();

            builder.Entity<Quotation>()
                .HasIndex(q => q.CustomerId);

            builder.Entity<Quotation>()
                .HasIndex(q => q.Status);

            // Campaign indexes
            builder.Entity<Campaign>()
                .HasIndex(c => c.Status);

            builder.Entity<Campaign>()
                .HasIndex(c => c.StartDate);

            // SupportTicket indexes
            builder.Entity<SupportTicket>()
                .HasIndex(st => st.TicketNumber)
                .IsUnique();

            builder.Entity<SupportTicket>()
                .HasIndex(st => st.CustomerId);

            builder.Entity<SupportTicket>()
                .HasIndex(st => st.Status);

            builder.Entity<SupportTicket>()
                .HasIndex(st => st.Priority);

            // KnowledgeBaseArticle indexes
            builder.Entity<KnowledgeBaseArticle>()
                .HasIndex(kba => kba.ArticleNumber)
                .IsUnique();

            builder.Entity<KnowledgeBaseArticle>()
                .HasIndex(kba => kba.Status);

            builder.Entity<KnowledgeBaseArticle>()
                .HasIndex(kba => kba.CategoryId);

            // TaxReport indexes
            builder.Entity<TaxReport>()
                .HasIndex(tr => tr.TaxPeriod);

            builder.Entity<TaxCertificate>()
                .HasIndex(tc => tc.CertificateNumber)
                .IsUnique();

            // JSON property configurations
            builder.Entity<KnowledgeBaseArticle>()
                .Property(kba => kba.Tags)
                .HasConversion(
                    v => v != null ? string.Join(',', v) : null,
                    v => v != null ? v.Split(',', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>()
                );

            builder.Entity<TaxReport>()
                .Property(tr => tr.ReportData)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<TaxCertificate>()
                .Property(tc => tc.CertificateData)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            #endregion
        }

        private void ConfigureFileManagementRelationships(ModelBuilder builder)
        {
            // DriveFile relationships
            builder.Entity<DriveFile>()
                .HasOne(df => df.ParentFolder)
                .WithMany(f => f.Files)
                .HasForeignKey(df => df.ParentFolderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<DriveFile>()
                .HasOne(df => df.Owner)
                .WithMany()
                .HasForeignKey(df => df.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<DriveFile>()
                .HasOne(df => df.PreviousVersion)
                .WithMany()
                .HasForeignKey(df => df.PreviousVersionId)
                .OnDelete(DeleteBehavior.Restrict);

            // DriveFolder relationships
            builder.Entity<DriveFolder>()
                .HasOne(df => df.ParentFolder)
                .WithMany(f => f.ChildFolders)
                .HasForeignKey(df => df.ParentFolderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<DriveFolder>()
                .HasOne(df => df.Owner)
                .WithMany()
                .HasForeignKey(df => df.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            // FileShare relationships
            builder.Entity<FileShare>()
                .HasOne(fs => fs.File)
                .WithMany(f => f.FileShares)
                .HasForeignKey(fs => fs.FileId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FileShare>()
                .HasOne(fs => fs.Folder)
                .WithMany(f => f.FolderShares)
                .HasForeignKey(fs => fs.FolderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FileShare>()
                .HasOne(fs => fs.SharedWithUser)
                .WithMany()
                .HasForeignKey(fs => fs.SharedWithUserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FileShare>()
                .HasOne(fs => fs.SharedWithRole)
                .WithMany()
                .HasForeignKey(fs => fs.SharedWithRoleId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FileShare>()
                .HasOne(fs => fs.SharedBy)
                .WithMany()
                .HasForeignKey(fs => fs.SharedById)
                .OnDelete(DeleteBehavior.Restrict);

            // FileVersion relationships
            builder.Entity<FileVersion>()
                .HasOne(fv => fv.File)
                .WithMany(f => f.FileVersions)
                .HasForeignKey(fv => fv.FileId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FileVersion>()
                .HasOne(fv => fv.CreatedBy)
                .WithMany()
                .HasForeignKey(fv => fv.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            // FileActivityLog relationships
            builder.Entity<FileActivityLog>()
                .HasOne(fal => fal.File)
                .WithMany(f => f.ActivityLogs)
                .HasForeignKey(fal => fal.FileId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FileActivityLog>()
                .HasOne(fal => fal.PerformedBy)
                .WithMany()
                .HasForeignKey(fal => fal.PerformedById)
                .OnDelete(DeleteBehavior.Restrict);

            // FileComment relationships
            builder.Entity<FileComment>()
                .HasOne(fc => fc.File)
                .WithMany(f => f.Comments)
                .HasForeignKey(fc => fc.FileId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FileComment>()
                .HasOne(fc => fc.ParentComment)
                .WithMany(fc => fc.Replies)
                .HasForeignKey(fc => fc.ParentCommentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<FileComment>()
                .HasOne(fc => fc.CreatedBy)
                .WithMany()
                .HasForeignKey(fc => fc.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            // DocumentSession relationships
            builder.Entity<DocumentSession>()
                .HasOne(ds => ds.File)
                .WithMany()
                .HasForeignKey(ds => ds.FileId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<DocumentSession>()
                .HasOne(ds => ds.StartedBy)
                .WithMany()
                .HasForeignKey(ds => ds.StartedById)
                .OnDelete(DeleteBehavior.Restrict);

            // SessionParticipant relationships
            builder.Entity<SessionParticipant>()
                .HasOne(sp => sp.Session)
                .WithMany(s => s.Participants)
                .HasForeignKey(sp => sp.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<SessionParticipant>()
                .HasOne(sp => sp.User)
                .WithMany()
                .HasForeignKey(sp => sp.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // UserStorage relationships
            builder.Entity<UserStorage>()
                .HasOne(us => us.User)
                .WithMany()
                .HasForeignKey(us => us.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<UserStorage>()
                .HasOne(us => us.StoragePool)
                .WithMany(sp => sp.PoolUsers)
                .HasForeignKey(us => us.StoragePoolId)
                .OnDelete(DeleteBehavior.SetNull);

            // FileUploadSession relationships
            builder.Entity<FileUploadSession>()
                .HasOne(fus => fus.Owner)
                .WithMany()
                .HasForeignKey(fus => fus.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            // UploadChunk relationships
            builder.Entity<UploadChunk>()
                .HasOne(uc => uc.Session)
                .WithMany(s => s.Chunks)
                .HasForeignKey(uc => uc.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure JSON properties
            builder.Entity<FileActivityLog>()
                .Property(fal => fal.OldValues)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<FileActivityLog>()
                .Property(fal => fal.NewValues)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<FileComment>()
                .Property(fc => fc.AnnotationData)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<DocumentSession>()
                .Property(ds => ds.SessionData)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<SessionParticipant>()
                .Property(sp => sp.CursorPosition)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            // Configure enums
            builder.Entity<FileUploadSession>()
                .Property(fus => fus.Status)
                .HasConversion<string>();

            // Indexes for performance
            builder.Entity<DriveFile>()
                .HasIndex(df => new { df.ParentFolderId, df.IsDeleted, df.IsFolder });

            builder.Entity<DriveFile>()
                .HasIndex(df => df.OwnerId);

            builder.Entity<DriveFile>()
                .HasIndex(df => new { df.OwnerId, df.IsDeleted, df.ModifiedAt });

            builder.Entity<FileShare>()
                .HasIndex(fs => new { fs.SharedWithUserId, fs.FileId });

            builder.Entity<FileShare>()
                .HasIndex(fs => new { fs.IsPublic, fs.FileId });

            builder.Entity<FileActivityLog>()
                .HasIndex(fal => new { fal.FileId, fal.PerformedAt });

            builder.Entity<FileComment>()
                .HasIndex(fc => new { fc.FileId, fc.CreatedAt });

            builder.Entity<UserStorage>()
                .HasIndex(us => us.UserId)
                .IsUnique();
        }
        private void ConfigureTalentCapabilityRelationships(ModelBuilder builder)
        {
            // EmployeeSkill relationships
            builder.Entity<EmployeeSkill>()
                .HasOne(es => es.Employee)
                .WithMany(e => e.EmployeeSkills)
                .HasForeignKey(es => es.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<EmployeeSkill>()
                .HasOne(es => es.Skill)
                .WithMany(sm => sm.EmployeeSkills)
                .HasForeignKey(es => es.SkillId)
                .OnDelete(DeleteBehavior.Restrict);

            // EmployeeEducation relationships
            builder.Entity<EmployeeEducation>()
                .HasOne(ee => ee.Employee)
                .WithMany(e => e.EmployeeEducations)
                .HasForeignKey(ee => ee.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<EmployeeEducation>()
                .HasOne(ee => ee.Document)
                .WithMany()
                .HasForeignKey(ee => ee.DocumentId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // Unique constraints
            builder.Entity<SkillMaster>()
                .HasIndex(sm => sm.Code)
                .IsUnique();
        }

        private void ConfigureOnboardingRelationships(ModelBuilder builder)
        {
            // OnboardingTemplate relationships
            builder.Entity<OnboardingTemplate>()
                .HasOne(ot => ot.Company)
                .WithMany()
                .HasForeignKey(ot => ot.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<OnboardingTemplate>()
                .HasOne(ot => ot.Department)
                .WithMany()
                .HasForeignKey(ot => ot.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            builder.Entity<OnboardingTemplate>()
                .HasOne(ot => ot.Designation)
                .WithMany()
                .HasForeignKey(ot => ot.DesignationId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            builder.Entity<OnboardingTemplate>()
                .HasOne(ot => ot.Location)
                .WithMany()
                .HasForeignKey(ot => ot.LocationId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // OnboardingTask relationships
            builder.Entity<OnboardingTask>()
                .HasOne(ot => ot.Template)
                .WithMany(ot => ot.OnboardingTasks)
                .HasForeignKey(ot => ot.TemplateId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<OnboardingTask>()
                .HasOne(ot => ot.AssignedToDesignation)
                .WithMany()
                .HasForeignKey(ot => ot.AssignedToRole)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // EmployeeOnboarding relationships
            builder.Entity<EmployeeOnboarding>()
                .HasOne(eo => eo.Employee)
                .WithMany()
                .HasForeignKey(eo => eo.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<EmployeeOnboarding>()
                .HasOne(eo => eo.Template)
                .WithMany(ot => ot.EmployeeOnboardings)
                .HasForeignKey(eo => eo.TemplateId)
                .OnDelete(DeleteBehavior.Restrict);

            // OnboardingTaskStatus relationships
            builder.Entity<OnboardingTaskStatus>()
                .HasOne(ots => ots.EmployeeOnboarding)
                .WithMany(eo => eo.TaskStatuses)
                .HasForeignKey(ots => ots.EmployeeOnboardingId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<OnboardingTaskStatus>()
                .HasOne(ots => ots.Task)
                .WithMany(ot => ot.TaskStatuses)
                .HasForeignKey(ots => ots.TaskId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<OnboardingTaskStatus>()
                .HasOne(ots => ots.AssignedToEmployee)
                .WithMany()
                .HasForeignKey(ots => ots.AssignedToEmployeeId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            builder.Entity<OnboardingTaskStatus>()
                .HasOne(ots => ots.EscalatedTo)
                .WithMany()
                .HasForeignKey(ots => ots.EscalatedToId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // Unique constraints
            builder.Entity<OnboardingTemplate>()
                .HasIndex(ot => ot.Name)
                .IsUnique();
        }

        private void ConfigureMobilityRelationships(ModelBuilder builder)
        {
            // Promotion relationships
            builder.Entity<Promotion>()
                .HasOne(p => p.Employee)
                .WithMany()
                .HasForeignKey(p => p.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Promotion>()
                .HasOne(p => p.OldDesignation)
                .WithMany()
                .HasForeignKey(p => p.OldDesignationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Promotion>()
                .HasOne(p => p.NewDesignation)
                .WithMany()
                .HasForeignKey(p => p.NewDesignationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Promotion>()
                .HasOne(p => p.OldDepartment)
                .WithMany()
                .HasForeignKey(p => p.OldDepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Promotion>()
                .HasOne(p => p.NewDepartment)
                .WithMany()
                .HasForeignKey(p => p.NewDepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Promotion>()
                .HasOne(p => p.NewCareerLevel)
                .WithMany()
                .HasForeignKey(p => p.NewCareerLevelId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            builder.Entity<Promotion>()
                .HasOne(p => p.ApprovedByEmployee)
                .WithMany()
                .HasForeignKey(p => p.ApprovedBy)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // Transfer relationships
            builder.Entity<Transfer>()
                .HasOne(t => t.Employee)
                .WithMany()
                .HasForeignKey(t => t.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Transfer>()
                .HasOne(t => t.OldDepartment)
                .WithMany()
                .HasForeignKey(t => t.OldDepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Transfer>()
                .HasOne(t => t.NewDepartment)
                .WithMany()
                .HasForeignKey(t => t.NewDepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Transfer>()
                .HasOne(t => t.OldLocation)
                .WithMany()
                .HasForeignKey(t => t.OldLocationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Transfer>()
                .HasOne(t => t.NewLocation)
                .WithMany()
                .HasForeignKey(t => t.NewLocationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Transfer>()
                .HasOne(t => t.OldReportingManager)
                .WithMany()
                .HasForeignKey(t => t.OldReportingManagerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Transfer>()
                .HasOne(t => t.NewReportingManager)
                .WithMany()
                .HasForeignKey(t => t.NewReportingManagerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Transfer>()
                .HasOne(t => t.ApprovedByEmployee)
                .WithMany()
                .HasForeignKey(t => t.ApprovedBy)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // Location relationships
            builder.Entity<Location>()
                .HasOne(l => l.Company)
                .WithMany()
                .HasForeignKey(l => l.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        private void ConfigureExpenseManagementRelationships(ModelBuilder builder)
        {
            // ExpenseClaim relationships - NO CASCADE DELETE
            builder.Entity<ExpenseClaim>()
                .HasOne(ec => ec.Employee)
                .WithMany()
                .HasForeignKey(ec => ec.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict); // Changed from Cascade to Restrict

            builder.Entity<ExpenseClaim>()
                .HasOne(ec => ec.Company)
                .WithMany()
                .HasForeignKey(ec => ec.CompanyId)
                .OnDelete(DeleteBehavior.Restrict); // Changed from Cascade to Restrict

            // ExpenseItem relationships - KEEP Cascade only for truly dependent entities
            builder.Entity<ExpenseItem>()
                .HasOne(ei => ei.ExpenseClaim)
                .WithMany(ec => ec.ExpenseItems)
                .HasForeignKey(ei => ei.ClaimId)
                .OnDelete(DeleteBehavior.Cascade); // Keep Cascade for dependent entities

            builder.Entity<ExpenseItem>()
                .HasOne(ei => ei.ClaimCategory)
                .WithMany(cc => cc.ExpenseItems)
                .HasForeignKey(ei => ei.ClaimCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ExpenseItem>()
                .HasOne(ei => ei.MileageRate)
                .WithMany(mr => mr.ExpenseItems)
                .HasForeignKey(ei => ei.MileageRateId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            builder.Entity<ExpenseItem>()
                .HasOne(ei => ei.Document)
                .WithMany()
                .HasForeignKey(ei => ei.DocumentId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // TaxCalculation relationships
            builder.Entity<TaxCalculation>()
                .HasOne(tc => tc.ExpenseItem)
                .WithMany(ei => ei.TaxCalculations)
                .HasForeignKey(tc => tc.ExpenseItemId)
                .OnDelete(DeleteBehavior.Cascade); // Keep Cascade for dependent entities

            // ApprovalWorkflow relationships
            builder.Entity<ApprovalWorkflow>()
                .HasOne(aw => aw.Company)
                .WithMany()
                .HasForeignKey(aw => aw.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            // ApprovalLevel relationships
            builder.Entity<ApprovalLevel>()
                .HasOne(al => al.Workflow)
                .WithMany(aw => aw.ApprovalLevels)
                .HasForeignKey(al => al.WorkflowId)
                .OnDelete(DeleteBehavior.Cascade); // Keep Cascade for dependent entities

            // ApprovalInstance relationships
            builder.Entity<ApprovalInstance>()
                .HasOne(ai => ai.Workflow)
                .WithMany(aw => aw.ApprovalInstances)
                .HasForeignKey(ai => ai.WorkflowId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ApprovalInstance>()
                .HasOne(ai => ai.ApprovalLevel)
                .WithMany(al => al.ApprovalInstances)
                .HasForeignKey(ai => ai.ApprovalLevelId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ApprovalInstance>()
                .HasOne(ai => ai.Approver)
                .WithMany()
                .HasForeignKey(ai => ai.ApproverId)
                .OnDelete(DeleteBehavior.Restrict);

            // AdvanceRequest relationships - NO CASCADE DELETE
            builder.Entity<AdvanceRequest>()
                .HasOne(ar => ar.Employee)
                .WithMany()
                .HasForeignKey(ar => ar.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict); // Changed from Cascade to Restrict

            builder.Entity<AdvanceRequest>()
                .HasOne(ar => ar.Company)
                .WithMany()
                .HasForeignKey(ar => ar.CompanyId)
                .OnDelete(DeleteBehavior.Restrict); // Changed from Cascade to Restrict

            // AdvanceSettlement relationships - KEEP Cascade for dependent entities
            builder.Entity<AdvanceSettlement>()
                .HasOne(asr => asr.AdvanceRequest)
                .WithMany(ar => ar.Settlements)
                .HasForeignKey(asr => asr.AdvanceRequestId)
                .OnDelete(DeleteBehavior.Cascade); // Keep Cascade for dependent entities

            builder.Entity<AdvanceSettlement>()
                .HasOne(asr => asr.ExpenseClaim)
                .WithMany()
                .HasForeignKey(asr => asr.ExpenseClaimId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // MileageRate relationships
            builder.Entity<MileageRate>()
                .HasOne(mr => mr.Company)
                .WithMany()
                .HasForeignKey(mr => mr.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            // PerDiemRate relationships
            builder.Entity<PerDiemRate>()
                .HasOne(pdr => pdr.Company)
                .WithMany()
                .HasForeignKey(pdr => pdr.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure JSON properties
            builder.Entity<ExpenseItem>()
                .Property(ei => ei.Attendees)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<ApprovalWorkflow>()
                .Property(aw => aw.ConditionalRoutingRules)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<AdvanceRequest>()
                .Property(ar => ar.RepaymentSchedule)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<TaxCalculation>()
                .Property(tc => tc.CalculationBreakdown)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            // Unique constraints
            builder.Entity<ExpenseClaim>()
                .HasIndex(ec => ec.ClaimNumber)
                .IsUnique();

            builder.Entity<ClaimCategory>()
                .HasIndex(cc => cc.Code)
                .IsUnique();

            builder.Entity<ApprovalWorkflow>()
                .HasIndex(aw => new { aw.CompanyId, aw.Name })
                .IsUnique();

            builder.Entity<AdvanceRequest>()
                .HasIndex(ar => ar.RequestNumber)
                .IsUnique();
        }

        private void ConfigureLeaveManagementRelationships(ModelBuilder builder)
        {
            // LeavePolicy relationships
            builder.Entity<LeavePolicy>()
                .HasOne(lp => lp.Company)
                .WithMany()
                .HasForeignKey(lp => lp.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<LeavePolicy>()
                .HasOne(lp => lp.LeaveType)
                .WithMany(lt => lt.LeavePolicies)
                .HasForeignKey(lp => lp.LeaveTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<LeavePolicy>()
                .HasOne(lp => lp.Location)
                .WithMany()
                .HasForeignKey(lp => lp.LocationId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            builder.Entity<LeavePolicy>()
                .HasOne(lp => lp.PolicyDocument)
                .WithMany()
                .HasForeignKey(lp => lp.PolicyDocumentId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // LeaveAllocation relationships
            builder.Entity<LeaveAllocation>()
                .HasOne(la => la.Employee)
                .WithMany()
                .HasForeignKey(la => la.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<LeaveAllocation>()
                .HasOne(la => la.LeavePolicy)
                .WithMany(lp => lp.LeaveAllocations)
                .HasForeignKey(la => la.LeavePolicyId)
                .OnDelete(DeleteBehavior.Restrict);

            // LeaveBalance relationships
            builder.Entity<LeaveBalance>()
                .HasOne(lb => lb.Employee)
                .WithMany()
                .HasForeignKey(lb => lb.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<LeaveBalance>()
                .HasOne(lb => lb.LeaveType)
                .WithMany()
                .HasForeignKey(lb => lb.LeaveTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            // LeaveApplication relationships
            builder.Entity<LeaveApplication>()
                .HasOne(la => la.Employee)
                .WithMany()
                .HasForeignKey(la => la.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<LeaveApplication>()
                .HasOne(la => la.LeaveType)
                .WithMany(lt => lt.LeaveApplications)
                .HasForeignKey(la => la.LeaveTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<LeaveApplication>()
                .HasOne(la => la.MedicalCertificate)
                .WithMany()
                .HasForeignKey(la => la.MedicalCertificateId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            builder.Entity<LeaveApplication>()
                .HasOne(la => la.ReplacementEmployee)
                .WithMany()
                .HasForeignKey(la => la.ReplacementEmployeeId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // LeaveCalendar relationships
            builder.Entity<LeaveCalendar>()
                .HasOne(lc => lc.Company)
                .WithMany()
                .HasForeignKey(lc => lc.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<LeaveCalendar>()
                .HasOne(lc => lc.Department)
                .WithMany()
                .HasForeignKey(lc => lc.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            builder.Entity<LeaveCalendar>()
                .HasOne(lc => lc.Location)
                .WithMany()
                .HasForeignKey(lc => lc.LocationId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // BlockPeriod relationships
            builder.Entity<BlockPeriod>()
                .HasOne(bp => bp.LeaveCalendar)
                .WithMany()
                .HasForeignKey(bp => bp.LeaveCalendarId)
                .OnDelete(DeleteBehavior.Cascade);

            // HolidayList relationships
            builder.Entity<HolidayList>()
                .HasOne(hl => hl.Company)
                .WithMany()
                .HasForeignKey(hl => hl.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            // HolidayEntry relationships
            builder.Entity<HolidayEntry>()
                .HasOne(he => he.HolidayList)
                .WithMany(hl => hl.HolidayEntries)
                .HasForeignKey(he => he.HolidayListId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure JSON properties
            builder.Entity<LeaveType>()
                .Property(lt => lt.CarryForwardPolicy)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<LeaveApplication>()
                .Property(la => la.StatusHistory)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<LeaveCalendar>()
                .Property(lc => lc.CalendarData)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            // Unique constraints
            builder.Entity<LeaveType>()
                .HasIndex(lt => lt.Code)
                .IsUnique();

            builder.Entity<HolidayList>()
                .HasIndex(hl => new { hl.CompanyId, hl.Name })
                .IsUnique();
        }

        private void ConfigureReminderAutomationRelationships(ModelBuilder builder)
        {
            // ReminderTemplate relationships
            builder.Entity<ReminderTemplate>()
                .HasOne(rt => rt.Category)
                .WithMany(rc => rc.ReminderTemplates)
                .HasForeignKey(rt => rt.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // AutomatedReminder relationships
            builder.Entity<AutomatedReminder>()
                .HasOne(ar => ar.Template)
                .WithMany(rt => rt.AutomatedReminders)
                .HasForeignKey(ar => ar.TemplateId)
                .OnDelete(DeleteBehavior.Restrict);

            // NotificationDeliveryLog relationships
            builder.Entity<NotificationDeliveryLog>()
                .HasOne(ndl => ndl.Reminder)
                .WithMany(ar => ar.DeliveryLogs)
                .HasForeignKey(ndl => ndl.ReminderId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure JSON properties
            builder.Entity<ReminderTemplate>()
                .Property(rt => rt.TriggerConditions)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<ReminderTemplate>()
                .Property(rt => rt.RecurrencePattern)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<ReminderTemplate>()
                .Property(rt => rt.RetryConfiguration)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<ReminderTemplate>()
                .Property(rt => rt.EscalationPolicy)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            // Store DeliveryChannels as comma-separated text; use null-safe converter and a ValueComparer for change-tracking
            var deliveryChannelsConverter = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<ReminderChannel[], string>(
                v => v == null ? string.Empty : string.Join(',', v.Select(c => c.ToString())),
                v => string.IsNullOrEmpty(v) ? Array.Empty<ReminderChannel>() : v.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(e => Enum.Parse<ReminderChannel>(e)).ToArray()
            );

            var deliveryChannelsComparer = new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<ReminderChannel[]>(
                (a, b) => (a == null && b == null) || (a != null && b != null && a.SequenceEqual(b)),
                a => a == null ? 0 : a.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
                a => a == null ? Array.Empty<ReminderChannel>() : a.ToArray()
            );

            var deliveryChannelsProperty = builder.Entity<ReminderTemplate>()
                .Property(rt => rt.DeliveryChannels);

            deliveryChannelsProperty.HasConversion(deliveryChannelsConverter);
            // Set comparer on the property's metadata
            deliveryChannelsProperty.Metadata.SetValueComparer(deliveryChannelsComparer);
            deliveryChannelsProperty.HasColumnType("text");

            builder.Entity<AutomatedReminder>()
                .Property(ar => ar.Payload)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<NotificationDeliveryLog>()
                .Property(ndl => ndl.Metadata)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );
            builder.Entity<Employee>()
               .HasOne(e => e.EmployeeProfile)
               .WithOne(ep => ep.Employee)
               .HasForeignKey<EmployeeProfile>(ep => ep.EmployeeId)
               .OnDelete(DeleteBehavior.Cascade);

            // Unique constraints
            builder.Entity<ReminderTemplate>()
                .HasIndex(rt => rt.Name)
                .IsUnique();

            builder.Entity<ReminderCategory>()
                .HasIndex(rc => rc.Code)
                .IsUnique();

            builder.Entity<EmployeeProfile>()
               .HasIndex(ep => ep.EmployeeId)
               .IsUnique();
        }

        private void ConfigureCoreEmployeeRelationships(ModelBuilder builder)
        {
           

            builder.Entity<Employee>()
                .HasOne(e => e.Company)
                .WithMany(c => c.Employees)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Employee>()
                .HasOne(e => e.CurrentDepartment)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.CurrentDepartmentId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            builder.Entity<Employee>()
                .HasOne(e => e.CurrentDesignation)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.CurrentDesignationId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);


            // EmergencyContact many-to-one with Employee
            builder.Entity<EmergencyContact>()
                .HasOne(ec => ec.Employee)
                .WithMany(e => e.EmergencyContacts)
                .HasForeignKey(ec => ec.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            // EmployeeDocument relationships
            builder.Entity<EmployeeDocument>()
                .HasOne(ed => ed.Employee)
                .WithMany(e => e.EmployeeDocuments)
                .HasForeignKey(ed => ed.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<EmployeeDocument>()
                .HasOne(ed => ed.DocumentType)
                .WithMany(dt => dt.EmployeeDocuments)
                .HasForeignKey(ed => ed.DocumentTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<EmployeeDocument>()
                .HasOne(ed => ed.SupersededBy)
                .WithMany(ed => ed.Supersedes)
                .HasForeignKey(ed => ed.SupersededById)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            // Configure JSON properties
            builder.Entity<Employee>()
                .Property(e => e.EmploymentEquityRace)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<EmployeeProfile>()
                .Property(ep => ep.PassportNumber)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            // Unique constraints
            builder.Entity<Employee>()
                .HasIndex(e => e.EmployeeNumber)
                .IsUnique();

            builder.Entity<Employee>()
                .HasIndex(e => e.WorkEmail)
                .IsUnique();

            builder.Entity<Employee>()
                .HasIndex(e => e.SAIdNumber)
                .IsUnique()
                .HasFilter("[SAIdNumber] IS NOT NULL");

            builder.Entity<EmployeeProfile>()
                .HasIndex(ep => ep.PersonalEmail)
                .IsUnique()
                .HasFilter("[PersonalEmail] IS NOT NULL");

            builder.Entity<EmployeeProfile>()
                .HasIndex(ep => ep.SARS_TaxNumber)
                .IsUnique()
                .HasFilter("[SARS_TaxNumber] IS NOT NULL");

           
        }

        private void ConfigureOrganizationStructureRelationships(ModelBuilder builder)
        {
            // Company self-referencing relationship
            builder.Entity<Company>()
                .HasOne(c => c.ParentCompany)
                .WithMany(c => c.Subsidiaries)
                .HasForeignKey(c => c.ParentCompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            // Department relationships - only configure the working ones
            builder.Entity<Department>()
                .HasOne(d => d.Company)
                .WithMany(c => c.Departments)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Department>()
                .HasOne(d => d.ParentDepartment)
                .WithMany(d => d.ChildDepartments)
                .HasForeignKey(d => d.ParentDepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Employee relationship to Department (for CurrentDepartment)
            builder.Entity<Employee>()
                .HasOne(e => e.CurrentDepartment)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.CurrentDepartmentId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            // Designation relationships
            builder.Entity<Designation>()
                .HasOne(d => d.JobFamily)
                .WithMany(jf => jf.Designations)
                .HasForeignKey(d => d.JobFamilyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Designation>()
                .HasOne(d => d.CareerLevel)
                .WithMany(cl => cl.Designations)
                .HasForeignKey(d => d.CareerLevelId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Designation>()
                .HasOne(d => d.ReportsToDesignation)
                .WithMany(d => d.ReportingDesignations)
                .HasForeignKey(d => d.ReportsToDesignationId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            // DepartmentDesignation relationships
            builder.Entity<DepartmentDesignation>()
                .HasOne(dd => dd.Department)
                .WithMany(d => d.DepartmentDesignations)
                .HasForeignKey(dd => dd.DepartmentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<DepartmentDesignation>()
                .HasOne(dd => dd.Designation)
                .WithMany(d => d.DepartmentDesignations)
                .HasForeignKey(dd => dd.DesignationId)
                .OnDelete(DeleteBehavior.Cascade);

            // Unique constraints
            builder.Entity<Company>()
                .HasIndex(c => c.Code)
                .IsUnique();

            builder.Entity<Company>()
                .HasIndex(c => c.RegistrationNumber)
                .IsUnique()
                .HasFilter("[RegistrationNumber] IS NOT NULL");

            builder.Entity<Department>()
                .HasIndex(d => new { d.CompanyId, d.DepartmentCode })
                .IsUnique();

            builder.Entity<Designation>()
                .HasIndex(d => d.Code)
                .IsUnique();

            builder.Entity<JobFamily>()
                .HasIndex(jf => jf.Code)
                .IsUnique();

            builder.Entity<CareerLevel>()
                .HasIndex(cl => cl.Code)
                .IsUnique();

            // Configure JSON properties
            builder.Entity<Company>()
                .Property(c => c.SupportedCurrencies)
                .HasConversion(
                    v => string.Join(',', v),
                    v => v.Split(',', StringSplitOptions.RemoveEmptyEntries)
                );
        }
        private void ConfigureIdentityRelationships(ModelBuilder builder)
        {
            // Configure UserRole composite key and relationships
            builder.Entity<UserRole>()
                .HasKey(ur => new { ur.UserId, ur.RoleId });

            builder.Entity<UserRole>()
                .HasOne(ur => ur.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(ur => ur.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<UserRole>()
                .HasOne(ur => ur.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(ur => ur.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure UserSystemAccess
            builder.Entity<UserSystemAccess>()
                .HasOne(usa => usa.User)
                .WithMany(u => u.SystemAccesses)
                .HasForeignKey(usa => usa.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }

        private void ConfigureCandidatePipelineRelationships(ModelBuilder builder)
        {
            // Workforce Planning relationships
            builder.Entity<StaffingPlanDetail>()
                .HasOne(spd => spd.StaffingPlan)
                .WithMany(sp => sp.StaffingPlanDetails)
                .HasForeignKey(spd => spd.StaffingPlanId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<JobRequisition>()
                .HasOne(jr => jr.StaffingPlanDetail)
                .WithMany(spd => spd.JobRequisitions)
                .HasForeignKey(jr => jr.StaffingPlanDetailId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<JobOpening>()
                .HasOne(jo => jo.JobRequisition)
                .WithMany(jr => jr.JobOpenings)
                .HasForeignKey(jo => jo.JobRequisitionId)
                .OnDelete(DeleteBehavior.Restrict);

            // Candidate Intake relationships
            builder.Entity<JobApplicant>()
                .HasOne(ja => ja.JobOpening)
                .WithMany(jo => jo.JobApplicants)
                .HasForeignKey(ja => ja.JobOpeningId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<InterviewRound>()
                .HasOne(ir => ir.JobOpening)
                .WithMany(jo => jo.InterviewRounds)
                .HasForeignKey(ir => ir.JobOpeningId)
                .OnDelete(DeleteBehavior.Cascade);

            // Interview Management relationships
            builder.Entity<Interview>()
                .HasOne(i => i.JobApplicant)
                .WithMany(ja => ja.Interviews)
                .HasForeignKey(i => i.JobApplicantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Interview>()
                .HasOne(i => i.InterviewRound)
                .WithMany(ir => ir.Interviews)
                .HasForeignKey(i => i.InterviewRoundId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<InterviewDetail>()
                .HasOne(id => id.Interview)
                .WithMany(i => i.InterviewDetails)
                .HasForeignKey(id => id.InterviewId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<InterviewFeedback>()
                .HasOne(iff => iff.Interview)
                .WithMany(i => i.InterviewFeedbacks)
                .HasForeignKey(iff => iff.InterviewId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<SkillAssessment>()
                .HasOne(sa => sa.InterviewFeedback)
                .WithMany(iff => iff.SkillAssessments)
                .HasForeignKey(sa => sa.InterviewFeedbackId)
                .OnDelete(DeleteBehavior.Cascade);

            // Conversion relationships
            builder.Entity<JobOffer>()
                .HasOne(jo => jo.JobApplicant)
                .WithMany(ja => ja.JobOffers)
                .HasForeignKey(jo => jo.JobApplicantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<EmployeeConversion>()
                .HasOne(ec => ec.JobOffer)
                .WithOne(jo => jo.EmployeeConversion)
                .HasForeignKey<EmployeeConversion>(ec => ec.JobOfferId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure JSON properties for SQL Server
            builder.Entity<JobRequisition>()
                .Property(jr => jr.RemunerationRange)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<JobRequisition>()
                .Property(jr => jr.EmploymentEquityTargets)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<JobOpening>()
                .Property(jo => jo.SourceChannels)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<InterviewFeedback>()
                .Property(iff => iff.CompetencyScores)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<InterviewFeedback>()
                .Property(iff => iff.PopiaAttachmentUrls)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<JobOffer>()
                .Property(jo => jo.OfferDetails)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<JobOffer>()
                .Property(jo => jo.ApprovalLineage)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );
        }

        private void ConfigureOfferReadinessRelationships(ModelBuilder builder)
        {
            // Offer Readiness relationships
            builder.Entity<OfferReadinessAudit>()
                .HasOne(ora => ora.JobApplicant)
                .WithMany(ja => ja.OfferReadinessAudits)
                .HasForeignKey(ora => ora.JobApplicantId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<CompensationValidationResult>()
                .HasOne(cvr => cvr.JobApplicant)
                .WithMany(ja => ja.CompensationValidationResults)
                .HasForeignKey(cvr => cvr.JobApplicantId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<CompensationEscalation>()
                .HasOne(ce => ce.JobApplicant)
                .WithMany(ja => ja.CompensationEscalations)
                .HasForeignKey(ce => ce.JobApplicantId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<OfferApproval>()
                .HasOne(oa => oa.JobOffer)
                .WithMany(jo => jo.OfferApprovals)
                .HasForeignKey(oa => oa.JobOfferId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<OfferDistribution>()
                .HasOne(od => od.JobOffer)
                .WithMany(jo => jo.OfferDistributions)
                .HasForeignKey(od => od.JobOfferId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<OfferResponse>()
                .HasOne(or => or.JobOffer)
                .WithMany(jo => jo.OfferResponses)
                .HasForeignKey(or => or.JobOfferId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<OfferComplianceUpdate>()
                .HasOne(ocu => ocu.JobOffer)
                .WithMany(jo => jo.OfferComplianceUpdates)
                .HasForeignKey(ocu => ocu.JobOfferId)
                .OnDelete(DeleteBehavior.Cascade);
        }

        private void ConfigureExitManagementRelationships(ModelBuilder builder)
        {
            // Grievance relationships with explicit configuration
            builder.Entity<Grievance>()
                .HasOne(g => g.Employee)
                .WithMany()
                .HasForeignKey(g => g.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Grievance>()
                .HasOne(g => g.AssignedToEmployee)
                .WithMany()
                .HasForeignKey(g => g.AssignedToEmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Grievance>()
                .HasOne(g => g.ResolutionByEmployee)
                .WithMany()
                .HasForeignKey(g => g.ResolutionByEmployeeId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Grievance>()
                .HasOne(g => g.GrievanceCategory)
                .WithMany(gc => gc.Grievances)
                .HasForeignKey(g => g.GrievanceCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // EmployeeResignation relationships
            builder.Entity<EmployeeResignation>()
                .HasOne(er => er.Employee)
                .WithMany()
                .HasForeignKey(er => er.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<EmployeeResignation>()
                .HasOne(er => er.ResignationType)
                .WithMany(rt => rt.EmployeeResignations)
                .HasForeignKey(er => er.ResignationTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            // ExitInterview relationships
            builder.Entity<ExitInterview>()
                .HasOne(ei => ei.Employee)
                .WithMany()
                .HasForeignKey(ei => ei.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ExitInterview>()
                .HasOne(ei => ei.Interviewer)
                .WithMany()
                .HasForeignKey(ei => ei.InterviewerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ExitInterview>()
                .HasOne(ei => ei.Resignation)
                .WithMany(er => er.ExitInterviews)
                .HasForeignKey(ei => ei.ResignationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ExitInterview>()
                .HasOne(ei => ei.QuestionnaireTemplate)
                .WithMany(qt => qt.ExitInterviews)
                .HasForeignKey(ei => ei.QuestionnaireTemplateId)
                .OnDelete(DeleteBehavior.Restrict);

            // FnfCalculation relationships
            builder.Entity<FnfCalculation>()
                .HasOne(fnf => fnf.Resignation)
                .WithMany(er => er.FnfCalculations)
                .HasForeignKey(fnf => fnf.ResignationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FnfCalculation>()
                .HasOne(fnf => fnf.BankDetails)
                .WithMany(ebd => ebd.FnfCalculations)
                .HasForeignKey(fnf => fnf.BankDetailsId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure JSON properties
            builder.Entity<Grievance>()
                .Property(g => g.Attachments)
                .HasConversion(
                    v => string.Join(',', v),
                    v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToArray()
                );

            builder.Entity<ExitInterview>()
                .Property(ei => ei.Responses)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<QuestionnaireTemplate>()
                .Property(qt => qt.Questions)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );

            builder.Entity<FnfCalculation>()
                .Property(fnf => fnf.CalculationDetails)
                .HasConversion(
                    v => v ?? string.Empty,
                    v => v
                );
        }

        private void ConfigureSafeDeleteBehaviors(ModelBuilder builder)
        {
            // Apply Restrict to all relationships with core entities
            var entityTypes = builder.Model.GetEntityTypes();

            foreach (var entityType in entityTypes)
            {
                var foreignKeys = entityType.GetForeignKeys();

                foreach (var foreignKey in foreignKeys)
                {
                    var principalEntityType = foreignKey.PrincipalEntityType.ClrType;

                    // Apply Restrict to relationships with these core entities
                    if (principalEntityType == typeof(Employee) ||
                        principalEntityType == typeof(Company) ||
                        principalEntityType == typeof(Department) ||
                        principalEntityType == typeof(Designation))
                    {
                        foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
                    }
                }
            }
        }

        #endregion

        private void SeedData(ModelBuilder builder)
        {
            // Use deterministic ids and concurrency stamps for seeded roles to ensure model is stable
            const string superAdminRoleId = "ROLE_SUPERADMIN";
            builder.Entity<ApplicationRole>().HasData(
                new ApplicationRole
                {
                    Id = superAdminRoleId,
                    Name = "SuperAdmin",
                    NormalizedName = "SUPERADMIN",
                    Description = "System Administrator with full access",
                    SystemModule = "ALL",
                    ConcurrencyStamp = "CS_SUPERADMIN"
                }
            );

            // Seed module-specific admin roles with stable ids
            var systems = new[]
            {
                new { Module = "ATS", Name = "Application Tracking System" },
                new { Module = "HRMS", Name = "Human Resource Management System" },
                new { Module = "CRMS", Name = "Customer Relationship Management System" },
                new { Module = "Books", Name = "Accounting System" },
                new { Module = "AMS", Name = "Assets Management System" }
            };

            foreach (var system in systems)
            {
                builder.Entity<ApplicationRole>().HasData(
                    new ApplicationRole
                    {
                        Id = $"ROLE_{system.Module}_ADMIN",
                        Name = $"{system.Module}_Admin",
                        NormalizedName = $"{system.Module.ToUpper()}_ADMIN",
                        Description = $"{system.Name} Administrator",
                        SystemModule = system.Module,
                        ConcurrencyStamp = $"CS_{system.Module}_ADMIN"
                    },
                    new ApplicationRole
                    {
                        Id = $"ROLE_{system.Module}_USER",
                        Name = $"{system.Module}_User",
                        NormalizedName = $"{system.Module.ToUpper()}_USER",
                        Description = $"{system.Name} User",
                        SystemModule = system.Module,
                        ConcurrencyStamp = $"CS_{system.Module}_USER"
                    }
                );
            }
        }
    }
}