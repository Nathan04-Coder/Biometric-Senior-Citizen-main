using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using CitizenAssistance.Models;
using CitizenAssistance.Services;

namespace CitizenAssistance.Controllers
{
    [Authorize]
    public class VerificationController : Controller
    {
        private readonly string connectionString = @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\Database2.mdf;Integrated Security=True";

        // GET: Verification
        public ActionResult Index()
        {
            return View(new VerificationViewModel());
        }

        // POST: Verification/Verify
        [HttpPost]
        public JsonResult Verify(string seniorIdNumber)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(seniorIdNumber))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Senior ID Number is required"
                    });
                }

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    
                    // Get senior details
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT s.Id, s.SeniorIdNumber, s.FullName, s.Age, s.Address, s.ContactNumber, s.RegisteredAt,
                               (SELECT COUNT(*) FROM Fingerprints f WHERE f.SeniorId = s.Id) as HasFingerprint,
                               (SELECT COUNT(*) FROM AssistanceRecords ar WHERE ar.SeniorId = s.Id) as TotalClaims,
                               (SELECT TOP 1 DateOfClaim FROM AssistanceRecords ar WHERE ar.SeniorId = s.Id ORDER BY DateOfClaim DESC) as LastClaim
                        FROM Seniors s
                        WHERE s.SeniorIdNumber = @SeniorIdNumber", conn))
                    {
                        cmd.Parameters.AddWithValue("@SeniorIdNumber", seniorIdNumber);
                        
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return Json(new
                                {
                                    success = true,
                                    data = new
                                    {
                                        id = Convert.ToInt32(reader["Id"]),
                                        fullName = reader["FullName"].ToString(),
                                        seniorIdNumber = reader["SeniorIdNumber"].ToString(),
                                        age = reader["Age"] != DBNull.Value ? Convert.ToInt32(reader["Age"]) : 0,
                                        address = reader["Address"] != DBNull.Value ? reader["Address"].ToString() : "",
                                        contactNumber = reader["ContactNumber"] != DBNull.Value ? reader["ContactNumber"].ToString() : "",
                                        hasFingerprint = Convert.ToInt32(reader["HasFingerprint"]) > 0,
                                        registeredAt = Convert.ToDateTime(reader["RegisteredAt"]).ToString("MMM d, yyyy"),
                                        totalClaims = Convert.ToInt32(reader["TotalClaims"]),
                                        lastClaim = reader["LastClaim"] != DBNull.Value ? Convert.ToDateTime(reader["LastClaim"]).ToString("MMM d, yyyy") : null
                                    }
                                });
                            }
                        }
                    }
                }

                return Json(new
                {
                    success = false,
                    message = "Senior citizen not found"
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Error during verification: " + ex.Message
                });
            }
        }

        // POST: Verification/VerifyFingerprint
        [HttpPost]
        public async Task<JsonResult> VerifyFingerprint()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("=== VERIFICATION START (from VerificationController) ===");
                
                // Initialize ZKTeco scanner using ZKFPService
                ZKFPService scanner = null;
                try
                {
                    scanner = new ZKFPService();
                    
                    // Initialize SDK
                    var initResult = await scanner.InitializeAsync();
                    if (!initResult.Item1 || initResult.Item3 == 0)
                    {
                        System.Diagnostics.Debug.WriteLine("Scanner initialization failed or no device found");
                        return Json(new { success = false, message = "Failed to initialize scanner or no device found." });
                    }

                    // Open device
                    var openResult = await scanner.OpenDeviceAsync(0);
                    if (!openResult.Item1)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to open device: {openResult.Item2}");
                        return Json(new { success = false, message = openResult.Item2 });
                    }

                    System.Diagnostics.Debug.WriteLine("Scanner opened successfully, waiting for fingerprint...");

                    // Capture single fingerprint for verification
                    var captureResult = await scanner.CaptureSingleFingerprintAsync();
                    byte[] capturedTemplate = captureResult.Item2;
                    
                    if (!captureResult.Item1 || capturedTemplate == null)
                    {
                        System.Diagnostics.Debug.WriteLine("Failed to capture fingerprint");
                        return Json(new { success = false, message = "Failed to capture fingerprint. Please try again." });
                    }
                    
                    System.Diagnostics.Debug.WriteLine($"Captured fingerprint, size: {capturedTemplate.Length}");

                    // Get all fingerprints from database
                    List<Fingerprint> allFingerprints = new List<Fingerprint>();
                    
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("SELECT Id, SeniorId, FingerprintTemplate, EnrolledAt FROM Fingerprints", conn))
                        {
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    allFingerprints.Add(new Fingerprint
                                    {
                                        Id = Convert.ToInt32(reader["Id"]),
                                        SeniorId = Convert.ToInt32(reader["SeniorId"]),
                                        FingerprintTemplate = (byte[])reader["FingerprintTemplate"],
                                        EnrolledAt = Convert.ToDateTime(reader["EnrolledAt"])
                                    });
                                }
                            }
                        }
                    }
                    
                    System.Diagnostics.Debug.WriteLine($"Loaded {allFingerprints.Count} fingerprints from database");

                    if (allFingerprints.Count == 0)
                    {
                        return Json(new { success = false, message = "No enrolled fingerprints found in the system." });
                    }

                    // Match against each stored fingerprint
                    int bestScore = 0;
                    Fingerprint bestMatch = null;

                    foreach (var storedFingerprint in allFingerprints)
                    {
                        var matchResult = await scanner.MatchTemplatesAsync(capturedTemplate, storedFingerprint.FingerprintTemplate);
                        bool matched = matchResult.Item1;
                        int score = matchResult.Item2;
                        
                        System.Diagnostics.Debug.WriteLine($"Match attempt with SeniorId {storedFingerprint.SeniorId}: matched={matched}, score={score}");

                        if (matched && score > bestScore)
                        {
                            bestScore = score;
                            bestMatch = storedFingerprint;
                        }
                    }

                    // If match found, return senior information
                    if (bestMatch != null)
                    {
                        System.Diagnostics.Debug.WriteLine($"MATCH FOUND! SeniorId: {bestMatch.SeniorId}, Score: {bestScore}");
                        
                        using (SqlConnection conn = new SqlConnection(connectionString))
                        {
                            conn.Open();
                            
                            int seniorId = bestMatch.SeniorId;
                            decimal assistanceAmount = 1000m; // Default assistance amount
                            
                            // Get senior details
                            using (SqlCommand cmd = new SqlCommand(@"
                                SELECT s.Id, s.SeniorIdNumber, s.FullName, s.DateOfBirth, s.Address, s.ContactNumber, s.RegisteredAt
                                FROM Seniors s
                                WHERE s.Id = @SeniorId", conn))
                            {
                                cmd.Parameters.AddWithValue("@SeniorId", seniorId);
                                
                                using (SqlDataReader reader = cmd.ExecuteReader())
                                {
                                    if (reader.Read())
                                    {
                                        // Calculate age from DateOfBirth
                                        DateTime dob = Convert.ToDateTime(reader["DateOfBirth"]);
                                        int age = DateTime.Now.Year - dob.Year;
                                        if (DateTime.Now < dob.AddYears(age)) age--;
                                        
                                        var seniorInfo = new
                                        {
                                            id = Convert.ToInt32(reader["Id"]),
                                            senior_id_number = reader["SeniorIdNumber"].ToString(),
                                            full_name = reader["FullName"].ToString(),
                                            date_of_birth = Convert.ToDateTime(reader["DateOfBirth"]).ToString("yyyy-MM-dd"),
                                            age = age,
                                            address = reader["Address"] != DBNull.Value ? reader["Address"].ToString() : "",
                                            contact_number = reader["ContactNumber"] != DBNull.Value ? reader["ContactNumber"].ToString() : "",
                                            registered_at = Convert.ToDateTime(reader["RegisteredAt"]).ToString("yyyy-MM-dd HH:mm:ss")
                                        };
                                        
                                        reader.Close();
                                        
                                        // Create assistance record
                                        System.Diagnostics.Debug.WriteLine("Creating assistance record...");
                                        using (SqlCommand insertCmd = new SqlCommand(@"
                                            INSERT INTO AssistanceRecords (SeniorId, Amount, DateOfClaim, Status, ClaimedAt)
                                            VALUES (@SeniorId, @Amount, @DateOfClaim, @Status, @ClaimedAt)", conn))
                                        {
                                            insertCmd.Parameters.AddWithValue("@SeniorId", seniorId);
                                            insertCmd.Parameters.AddWithValue("@Amount", assistanceAmount);
                                            insertCmd.Parameters.AddWithValue("@DateOfClaim", DateTime.Now);
                                            insertCmd.Parameters.AddWithValue("@Status", "Received");
                                            insertCmd.Parameters.AddWithValue("@ClaimedAt", DateTime.Now);
                                            
                                            insertCmd.ExecuteNonQuery();
                                            System.Diagnostics.Debug.WriteLine("Assistance record created successfully!");
                                        }
                                        
                                        return Json(new
                                        {
                                            success = true,
                                            matched = true,
                                            matchScore = bestScore,
                                            message = "Fingerprint verified successfully!",
                                            assistance_amount = assistanceAmount,
                                            senior = seniorInfo
                                        });
                                    }
                                }
                            }
                        }
                    }
                    
                    System.Diagnostics.Debug.WriteLine("No match found");
                    return Json(new { success = false, matched = false, message = "No matching fingerprint found. Please try again or contact administrator." });
                }
                finally
                {
                    scanner?.Dispose();
                    System.Diagnostics.Debug.WriteLine("Scanner disposed");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Verification error: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }
}
