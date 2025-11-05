using Sybil_MargretERP.Models.ATS.Candidate_Pipeline;

namespace Sybil_MargretERP.Models.ATS.Skills_and_Assessment_Insights
{
    #region ADDITIONAL MODELS (Add these to your Data context)
    public class DevelopmentPlan
    {
        public int Id { get; set; }
        public int JobApplicantId { get; set; }
        public string FocusAreas { get; set; } // JSON or comma-separated
        public string Status { get; set; } // Draft, Active, Completed
        public string CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public virtual JobApplicant JobApplicant { get; set; }
    }

    public class AssessmentExport
    {
        public int Id { get; set; }
        public int JobApplicantId { get; set; }
        public string ExportType { get; set; } // PDF, Excel, JSON
        public string RequestedBy { get; set; }
        public DateTime RequestedAt { get; set; }
        public string Status { get; set; } // Pending, Completed, Failed
        public virtual JobApplicant JobApplicant { get; set; }
    }

    public class ProbationPlan
    {
        public int Id { get; set; }
        public int EmployeeConversionId { get; set; }
        public string Goals { get; set; } // JSON structured goals
        public string Status { get; set; } // Active, Completed, Extended
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public virtual EmployeeConversion EmployeeConversion { get; set; }
    }

    // In your Models/ATS/Candidate_Pipeline/SkillAssessment.cs
    // In your Models/ATS/Candidate_Pipeline/SkillAssessment.cs
    public class SkillAssessment
    {
        public int Id { get; set; }
        public int InterviewFeedbackId { get; set; }
        public virtual InterviewFeedback InterviewFeedback { get; set; }

        public string SkillName { get; set; }
        public string SkillCategory { get; set; }
        public int Score { get; set; }

        // CORRECT ThresholdScore declaration
        public int ThresholdScore { get; set; } = 70; // Non-nullable with default value
        public bool ThresholdMet => Score >= ThresholdScore; // Simple calculation
        public bool IsMandatory { get; set; }

        public decimal Weight { get; set; } = 100;
        public string EvidenceNotes { get; set; }
        public DateTime AssessedAt { get; set; }
        public string AssessedBy { get; set; }
    }
    #endregion
}
