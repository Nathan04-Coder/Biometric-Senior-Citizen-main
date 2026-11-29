using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using CitizenAssistance.Models;

namespace CitizenAssistance.Controllers
{
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly string connectionString = @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\Database2.mdf;Integrated Security=True";

        // GET: Reports
        public ActionResult Index()
        {
            return View();
        }

        // GET: Reports/GetReportData
        public JsonResult GetReportData()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Get total seniors
                    int totalSeniors = 0;
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Seniors", conn))
                    {
                        totalSeniors = (int)cmd.ExecuteScalar();
                    }

                    // Get total distributed (all time)
                    decimal totalDistributed = 0;
                    using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(SUM(Amount), 0) FROM AssistanceRecords WHERE Status = 'Received'", conn))
                    {
                        totalDistributed = Convert.ToDecimal(cmd.ExecuteScalar());
                    }

                    // Calculate average age
                    int averageAge = 0;
                    using (SqlCommand cmd = new SqlCommand("SELECT AVG(DATEDIFF(YEAR, DateOfBirth, GETDATE())) FROM Seniors WHERE DateOfBirth IS NOT NULL", conn))
                    {
                        var result = cmd.ExecuteScalar();
                        averageAge = result != DBNull.Value ? Convert.ToInt32(result) : 0;
                    }

                    // Get fingerprint enrollment stats
                    int enrolledCount = 0;
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Fingerprints", conn))
                    {
                        enrolledCount = (int)cmd.ExecuteScalar();
                    }

                    int enrollmentRate = totalSeniors > 0 ? (enrolledCount * 100) / totalSeniors : 0;

                    // Get total records
                    int totalRecords = 0;
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM AssistanceRecords", conn))
                    {
                        totalRecords = (int)cmd.ExecuteScalar();
                    }

                    // Get assistance received count
                    int assistanceReceived = 0;
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM AssistanceRecords WHERE Status = 'Received'", conn))
                    {
                        assistanceReceived = (int)cmd.ExecuteScalar();
                    }

                    // Get pending claims count
                    int pendingClaims = 0;
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM AssistanceRecords WHERE Status = 'Pending'", conn))
                    {
                        pendingClaims = (int)cmd.ExecuteScalar();
                    }

                    // Get age distribution
                    var ageDistribution = new List<object>();
                    string ageDistQuery = @"
                        SELECT 
                            CASE 
                                WHEN DATEDIFF(YEAR, DateOfBirth, GETDATE()) BETWEEN 60 AND 65 THEN '60-65'
                                WHEN DATEDIFF(YEAR, DateOfBirth, GETDATE()) BETWEEN 66 AND 70 THEN '66-70'
                                WHEN DATEDIFF(YEAR, DateOfBirth, GETDATE()) BETWEEN 71 AND 75 THEN '71-75'
                                WHEN DATEDIFF(YEAR, DateOfBirth, GETDATE()) BETWEEN 76 AND 80 THEN '76-80'
                                WHEN DATEDIFF(YEAR, DateOfBirth, GETDATE()) > 80 THEN '81+'
                            END AS age_group,
                            COUNT(*) AS count
                        FROM Seniors
                        WHERE DateOfBirth IS NOT NULL
                        GROUP BY 
                            CASE 
                                WHEN DATEDIFF(YEAR, DateOfBirth, GETDATE()) BETWEEN 60 AND 65 THEN '60-65'
                                WHEN DATEDIFF(YEAR, DateOfBirth, GETDATE()) BETWEEN 66 AND 70 THEN '66-70'
                                WHEN DATEDIFF(YEAR, DateOfBirth, GETDATE()) BETWEEN 71 AND 75 THEN '71-75'
                                WHEN DATEDIFF(YEAR, DateOfBirth, GETDATE()) BETWEEN 76 AND 80 THEN '76-80'
                                WHEN DATEDIFF(YEAR, DateOfBirth, GETDATE()) > 80 THEN '81+'
                            END
                        ORDER BY age_group";

                    using (SqlCommand cmd = new SqlCommand(ageDistQuery, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                ageDistribution.Add(new
                                {
                                    age_group = reader["age_group"].ToString(),
                                    count = Convert.ToInt32(reader["count"])
                                });
                            }
                        }
                    }

                    // Get fingerprint enrollment status
                    var fingerprintStatus = new List<object>
                    {
                        new { status = "Not Enrolled", count = totalSeniors - enrolledCount },
                        new { status = "Enrolled", count = enrolledCount }
                    };

                    // Get monthly assistance distribution (last 6 months)
                    var monthlyAssistance = new List<object>();
                    var startDate = DateTime.Now.AddMonths(-6);
                    var currentDate = new DateTime(startDate.Year, startDate.Month, 1);
                    var endDate = DateTime.Now;

                    while (currentDate <= endDate)
                    {
                        var monthEnd = currentDate.AddMonths(1);
                        var monthKey = currentDate.ToString("MMM yyyy");

                        int pending = 0;
                        using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM AssistanceRecords WHERE Status = 'Pending' AND DateOfClaim >= @Start AND DateOfClaim < @End", conn))
                        {
                            cmd.Parameters.AddWithValue("@Start", currentDate);
                            cmd.Parameters.AddWithValue("@End", monthEnd);
                            pending = (int)cmd.ExecuteScalar();
                        }

                        int recipients = 0;
                        using (SqlCommand cmd = new SqlCommand("SELECT COUNT(DISTINCT SeniorId) FROM AssistanceRecords WHERE DateOfClaim >= @Start AND DateOfClaim < @End", conn))
                        {
                            cmd.Parameters.AddWithValue("@Start", currentDate);
                            cmd.Parameters.AddWithValue("@End", monthEnd);
                            recipients = (int)cmd.ExecuteScalar();
                        }

                        decimal amount = 0;
                        using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(SUM(Amount), 0) FROM AssistanceRecords WHERE Status = 'Received' AND DateOfClaim >= @Start AND DateOfClaim < @End", conn))
                        {
                            cmd.Parameters.AddWithValue("@Start", currentDate);
                            cmd.Parameters.AddWithValue("@End", monthEnd);
                            amount = Convert.ToDecimal(cmd.ExecuteScalar());
                        }

                        monthlyAssistance.Add(new
                        {
                            month = monthKey,
                            pending = pending,
                            recipients = recipients,
                            amount = amount
                        });

                        currentDate = monthEnd;
                    }

                    var response = new
                    {
                        success = true,
                        data = new
                        {
                            totalSeniors = totalSeniors,
                            totalDistributed = totalDistributed,
                            averageAge = averageAge,
                            enrollmentRate = enrollmentRate,
                            totalRegistered = totalSeniors,
                            fingerprintEnrolled = enrolledCount,
                            totalRecords = totalRecords,
                            assistanceReceived = assistanceReceived,
                            pendingClaims = pendingClaims,
                            ageDistribution = ageDistribution,
                            fingerprintStatus = fingerprintStatus,
                            monthlyAssistance = monthlyAssistance
                        }
                    };

                    return Json(response, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Error loading report data: " + ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        // GET: Reports/Export
        public ActionResult Export(DateTime? startDate, DateTime? endDate)
        {
            // Implement CSV export functionality
            // For now, return to index
            return RedirectToAction("Index", new { startDate, endDate });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }
}
