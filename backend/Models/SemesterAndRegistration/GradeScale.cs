
using System.Reflection.Metadata.Ecma335;

namespace AcademicAdvisingProject.Models.SemesterAndRegistration
{
    public class GradeScale
    {
    public string GradeLetter { get; set; }
    public string NameAr { get; set; }
        public decimal? MinPct { get; set; }
        public decimal? MaxPct { get; set; }
        public decimal MinPoints { get; set; }
        public decimal MaxPoints { get; set; }
        public bool IsPassing { get; set; }
        public bool CountsInGpa { get; set; }


    }
    
}
