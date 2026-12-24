namespace AcademicAdvisingProject.Models.RegistrationAndEnrollment
{
    public class RegistrationRequestItem
    {
        public int ItemId { get; set; }
        public int RequestId { get; set; }//FK→RegistrationRequests 
        public int CourseId { get; set; }//FK→Courses 
        public int? SourceRecItemId { get; set; }//FK→CourseRecommendationItems

    }
}



