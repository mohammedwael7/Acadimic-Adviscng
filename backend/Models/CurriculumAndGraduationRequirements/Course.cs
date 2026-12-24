namespace AcademicAdvisingProject.Models.CurriculumAndGraduationRequirements;

public class Course
{
    public int CourseId { get; set; }
    public required string CourseCode { get; set; }
    public required string TitleAr { get; set; }
    public string? TitleEn { get; set; }
    public int CreditHours { get; set; }
    public int LectureHours { get; set; }
    public short CourseLevel { get; set; }
    public int PracticalHours { get; set; }
    public short DefaultTermParity { get; set; }
    public int? DepartmentId { get; set; }
    public bool IsDepartmental { get; set; }
    public bool IsActive { get; set; } = true;

}
