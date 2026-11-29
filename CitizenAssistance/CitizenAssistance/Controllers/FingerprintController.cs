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
    public class FingerprintController : Controller
    {
        private readonly string connectionString = @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\Database2.mdf;Integrated Security=True";

        /// <summary>
        /// Quick test scanner connection (GET - no anti-forgery token needed)
        /// </summary>
        [HttpGet]
        public async Task<JsonResult> TestScannerQuick()
        {
            ZKFPService scanner = null;
            try
            {
                System.Diagnostics.Debug.WriteLine("=== QUICK SCANNER TEST ===");
                
                scanner = new ZKFPService();

                // Step 1: Initialize SDK
                var initResult = await scanner.InitializeAsync();
                bool initSuccess = initResult.Item1;
                string initMessage = initResult.Item2;
                int deviceCount = initResult.Item3;
                
                System.Diagnostics.Debug.WriteLine($"Init Result: {(initSuccess ? "SUCCESS" : "FAILED")} - Devices: {deviceCount}");
                
                if (!initSuccess || deviceCount == 0)
                {
                    return Json(new { 
                        success = false, 
                        message = deviceCount == 0 ? "❌ No scanner detected! Check USB connection." : initMessage,
                        step = "initialization",
                        deviceCount = deviceCount
                    }, JsonRequestBehavior.AllowGet);
                }

                // Step 2: Try to open device
                var openResult = await scanner.OpenDeviceAsync(0);
                bool openSuccess = openResult.Item1;
                string openMessage = openResult.Item2;
                
                System.Diagnostics.Debug.WriteLine($"Open Result: {(openSuccess ? "SUCCESS" : "FAILED")}");
                
                if (!openSuccess)
                {
                    return Json(new { 
                        success = false, 
                        message = "❌ Found scanner but cannot open it. It may be in use by another application.",
                        step = "device_open",
                        deviceCount = deviceCount
                    }, JsonRequestBehavior.AllowGet);
                }

                return Json(new
                {
                    success = true,
                    message = $"✅ Scanner is connected and ready! Found {deviceCount} device(s).",
                    deviceCount = deviceCount,
                    step = "complete"
                }, JsonRequestBehavior.AllowGet);
            }
            catch (DllNotFoundException dllEx)
            {
                System.Diagnostics.Debug.WriteLine($"DLL NOT FOUND: {dllEx.Message}");
                return Json(new { 
                    success = false, 
                    message = $"❌ ZKTeco SDK DLL missing: {dllEx.Message}",
                    error = "DLL_NOT_FOUND"
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"TEST ERROR: {ex.Message}");
                return Json(new
                {
                    success = false,
                    message = $"❌ Scanner test error: {ex.Message}",
                    errorType = ex.GetType().Name
                }, JsonRequestBehavior.AllowGet);
            }
            finally
            {
                scanner?.Dispose();
            }
        }

        /// <summary>
        /// Test scanner using libzkfpcsharp (correct managed wrapper like Demo2)
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> TestScanner()
        {
            ZKFPService scanner = null;
            try
            {
                System.Diagnostics.Debug.WriteLine("=== SCANNER TEST START (libzkfpcsharp) ===");
                
                scanner = new ZKFPService();

                // Step 1: Initialize SDK
                System.Diagnostics.Debug.WriteLine("Test Step 1: Initializing SDK...");
                var initResult = await scanner.InitializeAsync();
                bool initSuccess = initResult.Item1;
                string initMessage = initResult.Item2;
                int deviceCount = initResult.Item3;
                System.Diagnostics.Debug.WriteLine($"Test Step 1 Result: {(initSuccess ? "SUCCESS" : "FAILED")} - {initMessage}");
                
                if (!initSuccess)
                {
                    return Json(new { 
                        success = false, 
                        message = initMessage,
                        step = "initialization",
                        deviceCount = deviceCount
                    });
                }

                // Step 2: Open device
                System.Diagnostics.Debug.WriteLine("Test Step 2: Opening device 0...");
                var openResult = await scanner.OpenDeviceAsync(0);
                bool openSuccess = openResult.Item1;
                string openMessage = openResult.Item2;
                System.Diagnostics.Debug.WriteLine($"Test Step 2 Result: {(openSuccess ? "SUCCESS" : "FAILED")} - {openMessage}");
                
                if (!openSuccess)
                {
                    return Json(new { 
                        success = false, 
                        message = openMessage,
                        step = "device_open",
                        deviceCount = deviceCount
                    });
                }

                // Step 3: Enroll fingerprint (3 captures)
                System.Diagnostics.Debug.WriteLine("Test Step 3: Starting enrollment (requires 3 finger scans)...");
                var enrollResult = await scanner.EnrollFingerprintAsync();
                bool enrollSuccess = enrollResult.Item1;
                byte[] template = enrollResult.Item2;
                string enrollMessage = enrollResult.Item3;
                System.Diagnostics.Debug.WriteLine($"Test Step 3 Result: {(enrollSuccess ? "SUCCESS" : "FAILED")} - {enrollMessage}");
                
                if (!enrollSuccess)
                {
                    return Json(new { 
                        success = false, 
                        message = enrollMessage,
                        step = "enrollment",
                        deviceCount = deviceCount
                    });
                }
                
                System.Diagnostics.Debug.WriteLine($"Template captured! Length: {template?.Length ?? 0} bytes");
                System.Diagnostics.Debug.WriteLine("=== SCANNER TEST COMPLETE ===");

                return Json(new
                {
                    success = true,
                    message = $"Scanner test successful! Template captured ({template.Length} bytes)",
                    templateSize = template.Length,
                    deviceCount = deviceCount,
                    step = "complete"
                });
            }
            catch (System.Runtime.InteropServices.COMException comEx)
            {
                System.Diagnostics.Debug.WriteLine($"=== COM EXCEPTION ===");
                System.Diagnostics.Debug.WriteLine($"Message: {comEx.Message}");
                System.Diagnostics.Debug.WriteLine($"HRESULT: 0x{comEx.HResult:X8}");
                System.Diagnostics.Debug.WriteLine($"Source: {comEx.Source}");
                System.Diagnostics.Debug.WriteLine($"Stack: {comEx.StackTrace}");
                return Json(new { 
                    success = false, 
                    message = $"COM error: {comEx.Message} (HRESULT: 0x{comEx.HResult:X8})",
                    error = comEx.ToString()
                });
            }
            catch (System.IO.FileNotFoundException fileEx)
            {
                System.Diagnostics.Debug.WriteLine($"=== FILE NOT FOUND ===");
                System.Diagnostics.Debug.WriteLine($"Message: {fileEx.Message}");
                System.Diagnostics.Debug.WriteLine($"FileName: {fileEx.FileName}");
                return Json(new { 
                    success = false, 
                    message = $"File not found: {fileEx.FileName}. Ensure libzkfpcsharp.dll is in bin folder.",
                    error = fileEx.ToString()
                });
            }
            catch (DllNotFoundException dllEx)
            {
                System.Diagnostics.Debug.WriteLine($"=== DLL NOT FOUND ===");
                System.Diagnostics.Debug.WriteLine($"Message: {dllEx.Message}");
                return Json(new { 
                    success = false, 
                    message = $"DLL not found: {dllEx.Message}. Ensure all SDK DLLs are in bin folder.",
                    error = dllEx.ToString()
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"=== TEST ERROR ===");
                System.Diagnostics.Debug.WriteLine($"Type: {ex.GetType().Name}");
                System.Diagnostics.Debug.WriteLine($"Message: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
                
                return Json(new
                {
                    success = false,
                    message = $"Scanner test error: {ex.Message}",
                    errorType = ex.GetType().Name,
                    error = ex.ToString()
                });
            }
            finally
            {
                // Clean up scanner resources
                scanner?.Dispose();
            }
        }

        /// <summary>
        /// Enroll fingerprint for a senior citizen
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> EnrollFingerprint(int seniorId, string fingerPosition = "Right Thumb")
        {
            try
            {
                // Check if senior exists
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    
                    using (SqlCommand cmd = new SqlCommand("SELECT Id FROM Seniors WHERE Id = @SeniorId", conn))
                    {
                        cmd.Parameters.AddWithValue("@SeniorId", seniorId);
                        var result = cmd.ExecuteScalar();
                        
                        if (result == null)
                        {
                            return Json(new { success = false, message = "Senior citizen not found." });
                        }
                    }

                    // Check if fingerprint already exists
                    using (SqlCommand cmd = new SqlCommand("SELECT Id FROM Fingerprints WHERE SeniorId = @SeniorId", conn))
                    {
                        cmd.Parameters.AddWithValue("@SeniorId", seniorId);
                        var result = cmd.ExecuteScalar();
                        
                        if (result != null)
                        {
                            return Json(new { success = false, message = "Fingerprint already enrolled for this senior. Please delete the existing one first." });
                        }
                    }

                    // Initialize ZKTeco scanner using libzkfpcsharp (same as Demo2)
                    ZKFPService scanner = null;
                    try
                    {
                        scanner = new ZKFPService();
                        
                        System.Diagnostics.Debug.WriteLine("=== ENROLLMENT START (libzkfpcsharp) ===");
                        
                        // Initialize SDK
                        System.Diagnostics.Debug.WriteLine("Step 1: Initializing SDK...");
                        var initResult = await scanner.InitializeAsync();
                        bool initSuccess = initResult.Item1;
                        string initMessage = initResult.Item2;
                        int deviceCount = initResult.Item3;
                        System.Diagnostics.Debug.WriteLine($"Step 1 Result: {(initSuccess ? "SUCCESS" : "FAILED")} - {initMessage}");
                        
                        if (!initSuccess || deviceCount == 0)
                        {
                            return Json(new { 
                                success = false, 
                                message = deviceCount == 0 ? "No scanner detected" : initMessage,
                                step = "initialization"
                            });
                        }

                        // Open device
                        System.Diagnostics.Debug.WriteLine("Step 2: Opening device...");
                        System.Diagnostics.Debug.WriteLine($"About to call scanner.OpenDeviceAsync(0)...");
                        var openResult = await scanner.OpenDeviceAsync(0);
                        bool openSuccess = openResult.Item1;
                        string openMessage = openResult.Item2;
                        System.Diagnostics.Debug.WriteLine($"Step 2 Result: {(openSuccess ? "SUCCESS" : "FAILED")} - {openMessage}");
                        
                        if (!openSuccess)
                        {
                            System.Diagnostics.Debug.WriteLine("!!! DEVICE OPEN FAILED !!!");
                            System.Diagnostics.Debug.WriteLine($"Error: {openMessage}");
                            return Json(new { 
                                success = false, 
                                message = openMessage,
                                step = "device_open"
                            });
                        }
                        
                        System.Diagnostics.Debug.WriteLine(">>> Device opened! LED should be lit now <<<");

                        // Start enrollment (requires 3 scans)
                        System.Diagnostics.Debug.WriteLine("Step 3: Starting enrollment (requires 3 finger scans)...");
                        var enrollResult = await scanner.EnrollFingerprintAsync();
                        bool enrollSuccess = enrollResult.Item1;
                        byte[] template = enrollResult.Item2;
                        string enrollMessage = enrollResult.Item3;
                        System.Diagnostics.Debug.WriteLine($"Step 3 Result: {(enrollSuccess ? "SUCCESS" : "FAILED")} - {enrollMessage}");
                        
                        if (!enrollSuccess || template == null)
                        {
                            return Json(new { 
                                success = false, 
                                message = enrollMessage,
                                step = "enrollment"
                            });
                        }
                        
                        System.Diagnostics.Debug.WriteLine($"Template captured! Length: {template?.Length ?? 0} bytes");
                        System.Diagnostics.Debug.WriteLine("Step 4: Saving to database...");

                        // Save to database (template is byte array)
                        using (SqlCommand cmd = new SqlCommand("INSERT INTO Fingerprints (SeniorId, FingerprintTemplate, EnrolledAt) VALUES (@SeniorId, @FingerprintTemplate, @EnrolledAt); SELECT SCOPE_IDENTITY();", conn))
                        {
                            cmd.Parameters.AddWithValue("@SeniorId", seniorId);
                            // Template is already byte array from merged capture
                            cmd.Parameters.AddWithValue("@FingerprintTemplate", template);
                            cmd.Parameters.AddWithValue("@EnrolledAt", DateTime.Now);
                            
                            int fingerprintId = Convert.ToInt32(cmd.ExecuteScalar());
                            
                            System.Diagnostics.Debug.WriteLine($"Step 4 Result: SUCCESS - FingerprintId: {fingerprintId}");
                            System.Diagnostics.Debug.WriteLine("=== ENROLLMENT COMPLETE ===");

                            return Json(new
                            {
                                success = true,
                                message = "Fingerprint enrolled successfully!",
                                fingerprintId = fingerprintId
                            });
                        }
                    }
                    finally
                    {
                        // Cleanup scanner
                        if (scanner != null)
                        {
                            scanner.Dispose();
                        }
                    }
                }
            }
            catch (DllNotFoundException dllEx)
            {
                System.Diagnostics.Debug.WriteLine($"=== DLL NOT FOUND ERROR ===");
                System.Diagnostics.Debug.WriteLine($"Message: {dllEx.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack: {dllEx.StackTrace}");
                return Json(new { 
                    success = false, 
                    message = $"ZKTeco SDK DLL not found: {dllEx.Message}. Please ensure libzkfp.dll is in the bin folder.",
                    error = dllEx.ToString()
                });
            }
            catch (BadImageFormatException imgEx)
            {
                System.Diagnostics.Debug.WriteLine($"=== BAD IMAGE FORMAT ERROR (x86/x64 mismatch) ===");
                System.Diagnostics.Debug.WriteLine($"Message: {imgEx.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack: {imgEx.StackTrace}");
                return Json(new { 
                    success = false, 
                    message = $"Platform mismatch error: {imgEx.Message}. The DLL architecture doesn't match the application.",
                    error = imgEx.ToString()
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"=== UNHANDLED EXCEPTION ===");
                System.Diagnostics.Debug.WriteLine($"Type: {ex.GetType().Name}");
                System.Diagnostics.Debug.WriteLine($"Message: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Inner Exception: {ex.InnerException.Message}");
                    System.Diagnostics.Debug.WriteLine($"Inner Stack: {ex.InnerException.StackTrace}");
                }
                
                string errorDetails = ex.Message;
                if (ex.InnerException != null)
                {
                    errorDetails += $" | Inner: {ex.InnerException.Message}";
                }
                
                return Json(new { 
                    success = false, 
                    message = $"Enrollment error: {errorDetails}",
                    errorType = ex.GetType().Name
                });
            }
        }

        /// <summary>
        /// Verify fingerprint against all enrolled seniors
        /// Returns matching senior information
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> VerifyFingerprint()
        {
            try
            {
                // Initialize ZKTeco scanner using ZKFPService
                ZKFPService scanner = null;
                try
                {
                    scanner = new ZKFPService();
                    
                    System.Diagnostics.Debug.WriteLine("=== VERIFICATION START ===");
                    
                    // Initialize SDK
                    var initResult = await scanner.InitializeAsync();
                    if (!initResult.Item1 || initResult.Item3 == 0)
                    {
                        return Json(new { success = false, message = "Failed to initialize scanner or no device found." });
                    }

                    // Open device
                    var openResult = await scanner.OpenDeviceAsync(0);
                    if (!openResult.Item1)
                    {
                        return Json(new { success = false, message = openResult.Item2 });
                    }

                    // Capture single fingerprint for verification
                    System.Diagnostics.Debug.WriteLine("Waiting for fingerprint to verify...");
                    var captureResult = await scanner.CaptureSingleFingerprintAsync();
                    byte[] capturedTemplate = captureResult.Item2;
                    
                    if (!captureResult.Item1 || capturedTemplate == null)
                    {
                        return Json(new { success = false, message = "Failed to capture fingerprint. Please try again." });
                    }
                    
                    System.Diagnostics.Debug.WriteLine($"Captured fingerprint for verification, size: {capturedTemplate.Length}");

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
                            using (SqlCommand cmd = new SqlCommand("SELECT Id, SeniorIdNumber, FullName, DateOfBirth, Address, ContactNumber, VotersIdPath, RegisteredAt FROM Seniors WHERE Id = @SeniorId", conn))
                            {
                                cmd.Parameters.AddWithValue("@SeniorId", bestMatch.SeniorId);
                                
                                using (SqlDataReader reader = cmd.ExecuteReader())
                                {
                                    if (reader.Read())
                                    {
                                        // Calculate age from DateOfBirth
                                        DateTime dob = Convert.ToDateTime(reader["DateOfBirth"]);
                                        int age = DateTime.Now.Year - dob.Year;
                                        if (DateTime.Now < dob.AddYears(age)) age--;
                                        
                                        return Json(new
                                        {
                                            success = true,
                                            matched = true,
                                            matchScore = bestScore,
                                            senior = new
                                            {
                                                seniorId = Convert.ToInt32(reader["Id"]),
                                                seniorIdNumber = reader["SeniorIdNumber"].ToString(),
                                                fullName = reader["FullName"].ToString(),
                                                dateOfBirth = Convert.ToDateTime(reader["DateOfBirth"]).ToString("yyyy-MM-dd"),
                                                age = age,
                                                address = reader["Address"] != DBNull.Value ? reader["Address"].ToString() : "",
                                                contactNumber = reader["ContactNumber"] != DBNull.Value ? reader["ContactNumber"].ToString() : "",
                                                votersIdPath = reader["VotersIdPath"] != DBNull.Value ? reader["VotersIdPath"].ToString() : "",
                                                registeredAt = Convert.ToDateTime(reader["RegisteredAt"]).ToString("yyyy-MM-dd HH:mm:ss")
                                            }
                                        });
                                    }
                                }
                            }
                        }
                    }
                    
                    System.Diagnostics.Debug.WriteLine("No match found");
                    return Json(new { success = true, matched = false, message = "No matching fingerprint found." });
                }
                finally
                {
                    scanner?.Dispose();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Verification error: {ex.Message}");
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        /// <summary>
        /// Verify fingerprint for a specific senior
        /// Used when you already know which senior to verify
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> VerifySeniorFingerprint(int seniorId)
        {
            try
            {
                // Get senior's fingerprint
                Fingerprint storedFingerprint = null;
                
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 Id, SeniorId, FingerprintTemplate, EnrolledAt FROM Fingerprints WHERE SeniorId = @SeniorId", conn))
                    {
                        cmd.Parameters.AddWithValue("@SeniorId", seniorId);
                        
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                storedFingerprint = new Fingerprint
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    SeniorId = Convert.ToInt32(reader["SeniorId"]),
                                    FingerprintTemplate = (byte[])reader["FingerprintTemplate"],
                                    EnrolledAt = Convert.ToDateTime(reader["EnrolledAt"])
                                };
                            }
                        }
                    }
                }

                if (storedFingerprint == null)
                {
                    return Json(new { success = false, message = "No fingerprint enrolled for this senior citizen." });
                }

                // Initialize ZKTeco scanner
                using (var scanner = new ZKTecoFingerprintScanner())
                {
                    // Initialize device
                    var initialized = await scanner.InitializeAsync();
                    if (!initialized)
                    {
                        return Json(new { success = false, message = "Failed to initialize ZKTeco fingerprint scanner." });
                    }

                    // Open device
                    var opened = await scanner.OpenDeviceAsync();
                    if (!opened)
                    {
                        return Json(new { success = false, message = "Failed to open ZKTeco fingerprint scanner device." });
                    }

                    // Verify fingerprint
                    var verifyResult = await scanner.VerifyFingerprintAsync(storedFingerprint.FingerprintTemplate);
                    bool verified = verifyResult.Item1;
                    int score = verifyResult.Item2;

                    return Json(new
                    {
                        success = true,
                        verified = verified,
                        matchScore = score,
                        message = verified
                            ? $"Fingerprint verified successfully! Match score: {score}"
                            : $"Fingerprint does not match. Score: {score}"
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Verification error: {ex.Message}");
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        /// <summary>
        /// Delete a fingerprint enrollment
        /// </summary>
        [HttpPost]
        public JsonResult DeleteFingerprint(int fingerprintId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    
                    using (SqlCommand cmd = new SqlCommand("SELECT FingerprintId FROM Fingerprints WHERE FingerprintId = @FingerprintId", conn))
                    {
                        cmd.Parameters.AddWithValue("@FingerprintId", fingerprintId);
                        var result = cmd.ExecuteScalar();
                        
                        if (result == null)
                        {
                            return Json(new { success = false, message = "Fingerprint not found." });
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand("DELETE FROM Fingerprints WHERE FingerprintId = @FingerprintId", conn))
                    {
                        cmd.Parameters.AddWithValue("@FingerprintId", fingerprintId);
                        cmd.ExecuteNonQuery();
                    }
                }

                return Json(new { success = true, message = "Fingerprint deleted successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }
}
