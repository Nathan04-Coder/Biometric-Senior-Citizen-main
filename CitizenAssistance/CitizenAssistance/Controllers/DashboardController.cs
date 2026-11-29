using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace CitizenAssistance.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly string connectionString = @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\Database2.mdf;Integrated Security=True";

        // GET: Dashboard
        public ActionResult Index()
        {
            // Dashboard data is loaded via AJAX call to GetDashboardData
            // This action just returns the view with no server-side model
            return View();
        }

        // GET: Dashboard/GetDashboardData - JSON endpoint for AJAX
        [HttpGet]
        public JsonResult GetDashboardData()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    int totalSeniors = 0;
                    int fingerprintEnrolled = 0;
                    int pendingClaims = 0;
                    decimal totalDistributed = 0;
                    int totalRecipients = 0;
                    decimal totalPendingAmount = 0;

                    // Get total seniors
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Seniors", conn))
                    {
                        totalSeniors = (int)cmd.ExecuteScalar();
                    }

                    // Get seniors with fingerprints
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(DISTINCT SeniorId) FROM Fingerprints", conn))
                    {
                        fingerprintEnrolled = (int)cmd.ExecuteScalar();
                    }

                    // Get total distributed amount
                    using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(SUM(Amount), 0) FROM AssistanceRecords WHERE Status = 'Received'", conn))
                    {
                        var result = cmd.ExecuteScalar();
                        totalDistributed = result != DBNull.Value ? Convert.ToDecimal(result) : 0;
                    }

                    // Get total recipients count
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM AssistanceRecords WHERE Status = 'Received'", conn))
                    {
                        totalRecipients = (int)cmd.ExecuteScalar();
                    }

                    // Get pending claims count
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM AssistanceRecords WHERE Status = 'Pending'", conn))
                    {
                        pendingClaims = (int)cmd.ExecuteScalar();
                    }

                    // Get total pending amount
                    using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(SUM(Amount), 0) FROM AssistanceRecords WHERE Status = 'Pending'", conn))
                    {
                        var result = cmd.ExecuteScalar();
                        totalPendingAmount = result != DBNull.Value ? Convert.ToDecimal(result) : 0;
                    }

                    // Get recent registrations with complete data
                    var recentRegistrations = new List<object>();
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT TOP 5 s.FullName, s.SeniorIdNumber, s.DateOfBirth, s.RegisteredAt
                        FROM Seniors s
                        ORDER BY s.RegisteredAt DESC", conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var dob = reader["DateOfBirth"] != DBNull.Value 
                                    ? Convert.ToDateTime(reader["DateOfBirth"]) 
                                    : (DateTime?)null;
                                
                                int age = 0;
                                if (dob.HasValue)
                                {
                                    age = DateTime.Now.Year - dob.Value.Year;
                                    if (DateTime.Now < dob.Value.AddYears(age)) age--;
                                }

                                recentRegistrations.Add(new
                                {
                                    fullName = reader["FullName"].ToString(),
                                    seniorId = reader["SeniorIdNumber"].ToString(),
                                    age = age,
                                    dateRegistered = Convert.ToDateTime(reader["RegisteredAt"]).ToString("MMM dd, yyyy")
                                });
                            }
                        }
                    }

                    return Json(new
                    {
                        success = true,
                        data = new
                        {
                            totalSeniors = totalSeniors,
                            fingerprintEnrolled = fingerprintEnrolled,
                            totalDistributed = totalDistributed,
                            totalRecipients = totalRecipients,
                            pendingClaims = pendingClaims,
                            totalPendingAmount = totalPendingAmount,
                            recentRegistrations = recentRegistrations
                        }
                    }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Error loading dashboard data: " + ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }
}
