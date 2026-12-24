using System.Runtime.CompilerServices;

namespace AcademicAdvisingProject.Models.RegistrationAndEnrollment
{
    public class Enrollment
    {
        public int EnrollmentId { get; set; }
        public int StudentId { get; set; }//FK→Students 
        public int CourseId { get; set; }//FK→Courses
        public int SemesterId { get; set; }//FK→Semesters 
        public int? OfferingId { get; set; } //FK→CourseOfferings  composet fk(CourseId,SemesterId,OfferingId)
        public int? RegistrationRequestItemId { get; set; } //FK→RegistrationRequestItems UQ

        public string Status { get; set; } //default : Registered

        public string? GradeLetter { get; set; }//FK→GradeScales

        public short CreditHoursAtEnrollment { get; set; }
        public String RegistrationMode { get; set; }//default : self

        public int RegisteredByUserId { get; set; } //FK→Users
        public int? OverrideId { get; set; } //FK→RuleOverrides  االستثناء المعتمد إن وُجد

        public decimal? PracticalScore { get; set; }
        public decimal? FinalWrittenScore { get; set; }
        public decimal? TotalScorePct { get; set; }
        public decimal? GradePoints { get; set; }
        public short AttemptNo { get; set; }

        public DateTime? WithdrawnAt { get; set; }
        public DateTime? GradeEnteredAt { get; set; }
        public DateTime? CreatedAt { get; set; } //SYSUTCDATETIME() 
        public DateTime? UpdatedAt { get; set; }
    }
}
