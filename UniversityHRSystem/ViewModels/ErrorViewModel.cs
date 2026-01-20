namespace CampusHRSystem.ViewModels
{
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }
        public string? ErrorMessage { get; set; }
        public string? StackTrace { get; set; }
        public string? ErrorCode { get; set; }
        public string? Source { get; set; }
        public DateTime ErrorTime { get; set; } = DateTime.Now;
        public string? UserMessage { get; set; }
        public string? Path { get; set; }
        public string? QueryString { get; set; }
        public string? UserAgent { get; set; }
        public string? UserIp { get; set; }
        public string? UserId { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
        public bool ShowErrorMessage => !string.IsNullOrEmpty(ErrorMessage);
        public bool ShowStackTrace => !string.IsNullOrEmpty(StackTrace);
    }
}
