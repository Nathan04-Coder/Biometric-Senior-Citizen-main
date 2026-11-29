using System;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using libzkfpcsharp;

namespace ScannerBridge
{
    /// <summary>
    /// Lightweight HTTP server that handles scanner operations
    /// Runs outside IIS with proper permissions
    /// </summary>
    class Program
    {
        private static IntPtr mDevHandle = IntPtr.Zero;
        private static IntPtr mDBHandle = IntPtr.Zero;
        private static readonly string databasePath = Path.GetFullPath(Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            @"..\..\..\CitizenAssistance\CitizenAssistance\App_Data\Database2.mdf"));
        private static readonly string connectionString =
            $@"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename={databasePath};Integrated Security=True";
        private const int REGISTER_FINGER_COUNT = 1;
        
        static void Main(string[] args)
        {
            Console.WriteLine("=== ZKTeco Scanner Bridge Server ===");
            Console.WriteLine("Starting HTTP listener on http://localhost:8765/ and http://127.0.0.1:8765/");
            
            HttpListener listener = new HttpListener();
            listener.Prefixes.Add("http://localhost:8765/");
            listener.Prefixes.Add("http://127.0.0.1:8765/");
            
            try
            {
                listener.Start();
                Console.WriteLine("✓ Server started successfully!");
                Console.WriteLine("✓ Ready to receive enrollment requests from web app");
                Console.WriteLine("\nPress Ctrl+C to stop...\n");
                
                while (true)
                {
                    HttpListenerContext context = listener.GetContext();
                    ThreadPool.QueueUserWorkItem((_) => HandleRequest(context));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: {ex.Message}");
                Console.WriteLine("\n⚠️  Try running as Administrator if you see access denied errors");
                Console.ReadKey();
            }
            finally
            {
                listener.Stop();
            }
        }

        static void HandleRequest(HttpListenerContext context)
        {
            HttpListenerRequest request = context.Request;
            HttpListenerResponse response = context.Response;
            
            // Enable CORS
            response.AddHeader("Access-Control-Allow-Origin", "*");
            response.AddHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            response.AddHeader("Access-Control-Allow-Headers", "Content-Type");
            
            if (request.HttpMethod == "OPTIONS")
            {
                response.StatusCode = 200;
                response.Close();
                return;
            }

            string responseString = "";
            
            try
            {
                string path = request.Url.AbsolutePath.ToLower();
                
                Console.WriteLine($"\n[{DateTime.Now:HH:mm:ss}] Request: {request.HttpMethod} {path}");
                
                if (path == "/enroll" && request.HttpMethod == "POST")
                {
                    // Parse request body for seniorId
                    string body = new System.IO.StreamReader(request.InputStream).ReadToEnd();
                    int seniorId = ParseSeniorId(body);
                    string fingerPosition = ParseFingerPosition(body);
                    
                    Console.WriteLine($"Enrolling fingerprint for Senior ID: {seniorId}, Position: {fingerPosition}");
                    
                    responseString = EnrollFingerprint(seniorId, fingerPosition);
                }
                else if (path == "/test")
                {
                    Console.WriteLine("Testing scanner...");
                    responseString = TestScanner();
                }
                else
                {
                    response.StatusCode = 404;
                    responseString = "{\"success\":false,\"message\":\"Unknown endpoint\"}";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: {ex.Message}");
                response.StatusCode = 500;
                responseString = $"{{\"success\":false,\"message\":\"{ex.Message.Replace("\"", "\\\"")}\",\"error\":\"Exception\"}}";
            }

            byte[] buffer = Encoding.UTF8.GetBytes(responseString);
            response.ContentType = "application/json";
            response.ContentLength64 = buffer.Length;
            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.Close();
        }

        static int ParseSeniorId(string body)
        {
            try
            {
                var parts = body.Split('&');
                foreach (var part in parts)
                {
                    if (part.StartsWith("seniorId="))
                        return int.Parse(part.Substring(9));
                }
            }
            catch { }
            return 0;
        }

        static string ParseFingerPosition(string body)
        {
            try
            {
                var parts = body.Split('&');
                foreach (var part in parts)
                {
                    if (part.StartsWith("fingerPosition="))
                        return Uri.UnescapeDataString(part.Substring(15));
                }
            }
            catch { }
            return "Right Thumb";
        }

        static string TestScanner()
        {
            try
            {
                Console.WriteLine("  → Initializing SDK...");
                int ret = zkfp2.Init();
                Console.WriteLine($"  → Init returned: {ret}");
                
                if (ret != 0)
                    return $"{{\"success\":false,\"message\":\"Init failed: {ret}\"}}";

                int count = zkfp2.GetDeviceCount();
                Console.WriteLine($"  → Device count: {count}");
                
                if (count == 0)
                {
                    zkfp2.Terminate();
                    return "{\"success\":false,\"message\":\"No scanner detected\"}";
                }

                mDevHandle = zkfp2.OpenDevice(0);
                Console.WriteLine($"  → Device handle: {mDevHandle}");
                
                if (mDevHandle == IntPtr.Zero)
                {
                    zkfp2.Terminate();
                    return "{\"success\":false,\"message\":\"Could not open device\"}";
                }

                mDBHandle = zkfp2.DBInit();
                Console.WriteLine($"  → Database handle: {mDBHandle}");

                zkfp2.CloseDevice(mDevHandle);
                zkfp2.Terminate();
                
                Console.WriteLine("  ✓ Test successful!");
                return $"{{\"success\":true,\"message\":\"Scanner ready! Found {count} device(s)\",\"deviceCount\":{count}}}";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  ✗ Test failed: {ex.Message}");
                return $"{{\"success\":false,\"message\":\"{ex.Message.Replace("\"", "\\\"")}\"}}";
            }
        }

        static string EnrollFingerprint(int seniorId, string fingerPosition)
        {
            try
            {
                // Step 1: Initialize
                Console.WriteLine("  → Step 1: Initializing...");
                int ret = zkfp2.Init();
                if (ret != 0)
                    return $"{{\"success\":false,\"message\":\"Init failed: {ret}\",\"step\":\"init\"}}";

                int count = zkfp2.GetDeviceCount();
                if (count == 0)
                {
                    zkfp2.Terminate();
                    return "{\"success\":false,\"message\":\"No scanner detected\",\"step\":\"device_count\"}";
                }

                // Step 2: Open device
                Console.WriteLine("  → Step 2: Opening device...");
                mDevHandle = zkfp2.OpenDevice(0);
                if (mDevHandle == IntPtr.Zero)
                {
                    zkfp2.Terminate();
                    return "{\"success\":false,\"message\":\"Could not open device\",\"step\":\"open_device\"}";
                }

                mDBHandle = zkfp2.DBInit();
                if (mDBHandle == IntPtr.Zero)
                {
                    zkfp2.CloseDevice(mDevHandle);
                    zkfp2.Terminate();
                    return "{\"success\":false,\"message\":\"Database init failed\",\"step\":\"db_init\"}";
                }

                // Step 3: Enroll (1 capture only)
                Console.WriteLine("  → Step 3: Capturing fingerprint...");
                byte[][] captures = new byte[REGISTER_FINGER_COUNT][];
                byte[] FPBuffer = new byte[2048];
                
                for (int i = 0; i < REGISTER_FINGER_COUNT; i++)
                {
                    Console.WriteLine($"  → Waiting for capture {i + 1}/{REGISTER_FINGER_COUNT}...");
                    Console.WriteLine($"     Place finger FLAT on scanner and press FIRMLY!");
                    
                    byte[] tempBuffer = new byte[2048];
                    int tempSize = 2048;
                    int timeout = 300; // 300 seconds (5 minutes)
                    int lastErrorCode = -999;
                    int sameErrorCount = 0;
                    
                    while (timeout > 0)
                    {
                        tempSize = 2048; // IMPORTANT: Reset size before each call!
                        ret = zkfp2.AcquireFingerprint(mDevHandle, FPBuffer, tempBuffer, ref tempSize);
                        
                        if (ret == 0) // Success
                        {
                            captures[i] = new byte[tempSize];
                            Array.Copy(tempBuffer, captures[i], tempSize);
                            Console.WriteLine($"  ✓ Capture {i + 1} successful! ({tempSize} bytes)");
                            break;
                        }
                        else
                        {
                            // Log error codes periodically
                            if (ret != lastErrorCode)
                            {
                                Console.WriteLine($"     [Debug] AcquireFingerprint error code: {ret}");
                                lastErrorCode = ret;
                                sameErrorCount = 0;
                            }
                            else
                            {
                                sameErrorCount++;
                                if (sameErrorCount % 50 == 0) // Every 5 seconds
                                {
                                    Console.WriteLine($"     Still waiting... (error {ret}, {timeout} seconds remaining)");
                                }
                            }
                        }
                        
                        Thread.Sleep(100);
                        timeout--;
                    }
                    
                    if (timeout == 0)
                    {
                        Cleanup();
                        return $"{{\"success\":false,\"message\":\"Timeout waiting for capture {i + 1}\",\"step\":\"capture\"}}";
                    }
                }

                // Step 4: Use the single template (no merge needed for 1 capture)
                Console.WriteLine("  → Step 4: Preparing template...");
                byte[] finalTemplate = captures[0];
                int regSize = finalTemplate.Length;
                
                Console.WriteLine($"  ✓ Template ready! Final template: {regSize} bytes");

                // Step 5: Save to database
                Console.WriteLine("  → Step 5: Saving to database...");
                
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    
                    // Check if already exists
                    using (SqlCommand checkCmd = new SqlCommand("SELECT FingerprintId FROM Fingerprints WHERE SeniorId = @SeniorId AND FingerPosition = @FingerPosition", conn))
                    {
                        checkCmd.Parameters.AddWithValue("@SeniorId", seniorId);
                        checkCmd.Parameters.AddWithValue("@FingerPosition", fingerPosition);
                        var existing = checkCmd.ExecuteScalar();
                        
                        if (existing != null)
                        {
                            Cleanup();
                            return "{\"success\":false,\"message\":\"Fingerprint already exists for this position\",\"step\":\"database\"}";
                        }
                    }
                    
                    // Insert new fingerprint
                    using (SqlCommand insertCmd = new SqlCommand("INSERT INTO Fingerprints (SeniorId, FingerPosition, TemplateData, CreatedAt) VALUES (@SeniorId, @FingerPosition, @TemplateData, @CreatedAt); SELECT SCOPE_IDENTITY();", conn))
                    {
                        insertCmd.Parameters.AddWithValue("@SeniorId", seniorId);
                        insertCmd.Parameters.AddWithValue("@FingerPosition", fingerPosition);
                        insertCmd.Parameters.AddWithValue("@TemplateData", finalTemplate);
                        insertCmd.Parameters.AddWithValue("@CreatedAt", DateTime.Now);
                        
                        int fingerprintId = Convert.ToInt32(insertCmd.ExecuteScalar());
                        
                        Cleanup();
                        
                        Console.WriteLine($"  ✓ Saved! Fingerprint ID: {fingerprintId}");
                        return $"{{\"success\":true,\"message\":\"Fingerprint enrolled successfully!\",\"fingerprintId\":{fingerprintId},\"templateSize\":{regSize}}}";
                    }
                }
            }
            catch (Exception ex)
            {
                Cleanup();
                Console.WriteLine($"  ✗ Enrollment failed: {ex.Message}");
                return $"{{\"success\":false,\"message\":\"{ex.Message.Replace("\"", "\\\"")}\",\"error\":\"Exception\"}}";
            }
        }

        static void Cleanup()
        {
            try
            {
                if (mDBHandle != IntPtr.Zero)
                {
                    zkfp2.DBFree(mDBHandle);
                    mDBHandle = IntPtr.Zero;
                }
                if (mDevHandle != IntPtr.Zero)
                {
                    zkfp2.CloseDevice(mDevHandle);
                    mDevHandle = IntPtr.Zero;
                }
                zkfp2.Terminate();
            }
            catch { }
        }
    }
}
