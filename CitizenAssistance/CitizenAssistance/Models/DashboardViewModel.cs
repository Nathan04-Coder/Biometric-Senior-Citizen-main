using System;
using System.Collections.Generic;

namespace CitizenAssistance.Models
{
    public class DashboardViewModel
    {
        public int TotalSeniors { get; set; }
        public int FingerprintEnrolled { get; set; }
        public double EnrollmentRate { get; set; }
        public decimal TotalDistributed { get; set; }
        public int PendingClaims { get; set; }
        public List<RecentActivity> RecentActivities { get; set; }

        public DashboardViewModel()
        {
            RecentActivities = new List<RecentActivity>();
        }
    }

    public class RecentActivity
    {
        public string Type { get; set; } // "registration" or "claim"
        public string Description { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
