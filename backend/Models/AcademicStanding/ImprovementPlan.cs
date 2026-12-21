using AcademicAdvisingProject.Models.SemesterAndRegistration;
using System.Net.NetworkInformation;
using System.Numerics;

namespace AcademicAdvisingProject.Models.AcademicStanding
{
    public class ImprovementPlan
    {
        public int RiskId { get; set; }
        public int StudentId { get; set; }
        public int SemesterId { get; set; }
        public string RiskType { get; set; }
        public string ScopeKey { get; set; }
        public string Severity { get; set; }
        public string Status { get; set; }
        public string? MetricName { get; set; }
        public double? MetricValue { get; set; }
        public string ReasonText { get; set; }
        public string? RecommendedNextStep { get; set; }
        public int FirstDetectedRunId { get; set; }
        public int LastEvaluatedRunId { get; set; }
        public int OccurrenceCount { get; set; }
        public DateTime DetectedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }

    }
}
