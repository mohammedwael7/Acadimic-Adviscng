namespace AcademicAdvisingProject.Models.IdentityAndAccess
{
    public class Student
    {
        public int StudentId { get; set; }
        public int UserId { get; set; } //FK→Users UQ
        public int DivisionId { get; set; } //FK→Divisions 
        public string StudentNumber { get; set; } //UQ 
        public short AcademicLevel { get; set; }  //Default  1
        public int ProgramId { get; set; } //FK→Programs
        public int AdmissionSemesterId { get; set; } //FK→Semesters
        public string Status { get; set; } //Default  'Active'

        public DateOnly? GraduationDate { get; set; }
        public DateTime CreatedAt { get; set; } //Default : SYSUTCDATETIME()
        public DateTime? UpdatedAt { get; set; } 
    }
}
