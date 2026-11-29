using System;
using System.Collections.Generic;

namespace CitizenAssistance.Models
{
    public class ReportViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalSeniors { get; set; }
        public int NewRegistrations { get; set; }
        public int TotalClaims { get; set; }
        public decimal TotalAmountDistributed { get; set; }
        public List<MonthlyData> MonthlyData { get; set; }
        public List<Senior> RecentRegistrations { get; set; }

        public ReportViewModel()
        {
            MonthlyData = new List<MonthlyData>();
            RecentRegistrations = new List<Senior>();
        }
    }

    public class MonthlyData
    {
        public string Month { get; set; }
        public int Registrations { get; set; }
        public int Claims { get; set; }
        public decimal AmountDistributed { get; set; }
    }
}
