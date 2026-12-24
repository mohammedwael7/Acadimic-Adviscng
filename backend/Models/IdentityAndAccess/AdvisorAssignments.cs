namespace AcademicAdvisingProject.Models.IdentityAndAccess
{
    public class AdvisorAssignments
    {
         public int AssignmentId {  get; set; }
         public int StudentId {  get; set; }//FK→Students 
        public int AdvisorId {  get; set; } //FK→Advisors 
        public DateOnly EffectiveFrom {  get; set; }
        public DateOnly? EffectiveTo {  get; set; }
        public int AssignedByUserId { get; set; } //FK→Users 
        public  string? Reason {  get; set; }
    }
}
