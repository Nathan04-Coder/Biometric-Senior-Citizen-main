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
    public class RecordsController : Controller
    {
        private readonly string connectionString = @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\Database2.mdf;Integrated Security=True";

        // GET: Records
        public ActionResult Index()
        {
            return View();
        }

        // GET: Records/GetAll
        public JsonResult GetAll()
        {
            try
            {
                var records = new List<object>();
                decimal totalDistributed = 0;
                decimal pendingAmount = 0;
                int recipients = 0;
                int totalRecords = 0;

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Get all records with senior information
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT ar.Id, ar.SeniorId, ar.Amount, ar.DateOfClaim, ar.ClaimedAt, ar.Status,
                               s.SeniorIdNumber, s.FullName
                        FROM AssistanceRecords ar
                        INNER JOIN Seniors s ON ar.SeniorId = s.Id
                        ORDER BY ar.DateOfClaim DESC", conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var status = reader["Status"].ToString();
                                var amount = Convert.ToDecimal(reader["Amount"]);

                                records.Add(new
                                {
                                    id = Convert.ToInt32(reader["Id"]),
                                    senior_name = reader["FullName"].ToString(),
                                    senior_id_number = reader["SeniorIdNumber"].ToString(),
                                    date_of_claim = Convert.ToDateTime(reader["DateOfClaim"]).ToString("yyyy-MM-dd"),
                                    amount = amount,
                                    status = status
                                });

                                totalRecords++;

                                if (status == "Received")
                                {
                                    totalDistributed += amount;
                                    recipients++;
                                }
                                else if (status == "Pending")
                                {
                                    pendingAmount += amount;
                                }
                            }
                        }
                    }
                }

                return Json(new
                {
                    success = true,
                    data = new
                    {
                        summary = new
                        {
                            totalDistributed = totalDistributed,
                            pendingAmount = pendingAmount,
                            recipients = recipients,
                            totalRecords = totalRecords
                        },
                        records = records
                    }
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Error loading records: " + ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: Records/UpdateStatus
        [HttpPost]
        public JsonResult UpdateStatus(int id, string status)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    
                    using (SqlCommand cmd = new SqlCommand("SELECT Id FROM AssistanceRecords WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        var result = cmd.ExecuteScalar();
                        
                        if (result == null)
                        {
                            return Json(new { success = false, message = "Record not found" });
                        }
                    }

                    string updateQuery = "UPDATE AssistanceRecords SET Status = @Status";
                    if (status == "Received")
                    {
                        updateQuery += ", ClaimedAt = @ClaimedAt";
                    }
                    updateQuery += " WHERE Id = @Id";

                    using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@Status", status);
                        cmd.Parameters.AddWithValue("@Id", id);
                        if (status == "Received")
                        {
                            cmd.Parameters.AddWithValue("@ClaimedAt", DateTime.UtcNow);
                        }
                        
                        cmd.ExecuteNonQuery();
                    }
                }

                return Json(new { success = true, message = "Status updated successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error updating status: " + ex.Message });
            }
        }

        // POST: Records/Add
        [HttpPost]
        public JsonResult Add(int seniorId, decimal amount)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    
                    using (SqlCommand cmd = new SqlCommand("SELECT Id FROM Seniors WHERE Id = @SeniorId", conn))
                    {
                        cmd.Parameters.AddWithValue("@SeniorId", seniorId);
                        var result = cmd.ExecuteScalar();
                        
                        if (result == null)
                        {
                            return Json(new { success = false, message = "Senior not found" });
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand("INSERT INTO AssistanceRecords (SeniorId, Amount, DateOfClaim, Status) VALUES (@SeniorId, @Amount, @DateOfClaim, @Status)", conn))
                    {
                        cmd.Parameters.AddWithValue("@SeniorId", seniorId);
                        cmd.Parameters.AddWithValue("@Amount", amount);
                        cmd.Parameters.AddWithValue("@DateOfClaim", DateTime.UtcNow);
                        cmd.Parameters.AddWithValue("@Status", "Pending");
                        
                        cmd.ExecuteNonQuery();
                    }
                }

                return Json(new { success = true, message = "Record added successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error adding record: " + ex.Message });
            }
        }

        // POST: Records/Delete
        [HttpPost]
        public JsonResult Delete(int id)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    
                    using (SqlCommand cmd = new SqlCommand("SELECT Id FROM AssistanceRecords WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        var result = cmd.ExecuteScalar();
                        
                        if (result == null)
                        {
                            return Json(new { success = false, message = "Record not found" });
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand("DELETE FROM AssistanceRecords WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                }

                return Json(new { success = true, message = "Record deleted successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error deleting record: " + ex.Message });
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }
}
