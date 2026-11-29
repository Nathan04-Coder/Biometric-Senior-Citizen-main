using System.Collections.Generic;

namespace CitizenAssistance.Models
{
    public class RecordsViewModel
    {
        public List<AssistanceRecord> Records { get; set; }
        public int TotalRecords { get; set; }
        public int PendingCount { get; set; }
        public int ReceivedCount { get; set; }
        public decimal TotalAmount { get; set; }

        public RecordsViewModel()
        {
            Records = new List<AssistanceRecord>();
        }
    }
}
