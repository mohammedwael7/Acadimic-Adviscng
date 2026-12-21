namespace AcademicAdvisingProject.Models.RegistrationAndEnrollment
{
    public class RegistrationValidationResult
    {
        public long ValidationId {  get; set; }
        public int RequestId {  get; set; }   //FK→RegistrationRequests
        public int? ItemId {  get; set; }    //FK→RegistrationRequestItems
        public string RuleCode {  get; set; }
        public string Severity {  get; set; }
        public string Message {  get; set; }

        public DateTime ValidatedAt { get; set; }
    }
}
