namespace AcademicAdvisingProject.Models.SemesterAndRegistration
{
    public class AcademicStanding

    {
        public int Standingcode { get; set; }
        public string NameAr { get; set; }
        public string NameEn { get; set; }
        public bool IsActive { get; set; }  
        public decimal MinGPA { get; set; }    
        public short MaxcreditLoad { get; set; }
        public short MincreditLoad { get; set; }

    }
}
