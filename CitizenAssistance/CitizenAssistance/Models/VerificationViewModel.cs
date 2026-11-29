namespace CitizenAssistance.Models
{
    public class VerificationViewModel
    {
        public string SeniorIdNumber { get; set; }
        public Senior Senior { get; set; }
        public bool IsVerified { get; set; }
        public string Message { get; set; }
    }
}
