using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace CitizenAssistance.Services
{
    /// <summary>
    /// ZKTeco Fingerprint Scanner Service
    /// This service interfaces with ZKTeco USB fingerprint readers using the libzkfp SDK
    /// 
    /// IMPORTANT: Place libzkfp.dll and libzkfpengx.dll in the bin folder (x86 or x64 based on your build)
    /// SDK Location: ZKFinger SDK 5.0.0.30 (32)\c\libs\
    /// </summary>
    public class ZKTecoFingerprintScanner : IDisposable
    {
        private IntPtr _deviceHandle = IntPtr.Zero;
        private IntPtr _dbHandle = IntPtr.Zero;
        private bool _isInitialized = false;

        // ZKTeco SDK Constants
        private const int ZKFP_ERR_OK = 0;
        private const int ZKFP_ERR_INITLIB = -1;
        private const int ZKFP_ERR_INIT = -2;
        private const int ZKFP_ERR_NO_DEVICE = -3;
        private const int ZKFP_ERR_NOT_SUPPORT = -4;
        private const int ZKFP_ERR_INVALID_PARAM = -5;
        private const int ZKFP_ERR_OPEN = -6;
        private const int ZKFP_ERR_INVALID_HANDLE = -7;
        private const int ZKFP_ERR_CAPTURE = -8;
        private const int ZKFP_ERR_EXTRACT_FP = -9;
        private const int ZKFP_ERR_ABSORT = -10;
        private const int ZKFP_ERR_MEMORY_NOT_ENOUGH = -11;
        private const int ZKFP_ERR_BUSY = -12;
        private const int ZKFP_ERR_ADD_FINGER = -13;
        private const int ZKFP_ERR_DEL_FINGER = -14;
        private const int ZKFP_ERR_FAIL = -17;
        private const int ZKFP_ERR_CANCEL = -18;
        private const int ZKFP_ERR_VERIFY = -20;
        private const int ZKFP_ERR_MERGE = -22;
        private const int ZKFP_ERR_NOT_OPENED = -23;
        private const int ZKFP_ERR_NOT_INIT = -24;
        private const int ZKFP_ERR_ALREADY_INIT = -25;
        private const int ZKFP_ERR_FAKE_FINGER = -27;

        // Template sizes
        private const int TEMPLATE_SIZE = 2048;

        #region ZKTeco SDK P/Invoke Declarations

        [DllImport("libzkfp.dll", EntryPoint = "ZKFPM_Init", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_Init();

        [DllImport("libzkfp.dll", EntryPoint = "ZKFPM_Terminate", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_Terminate();

        [DllImport("libzkfp.dll", EntryPoint = "ZKFPM_GetDeviceCount", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_GetDeviceCount();

        [DllImport("libzkfp.dll", EntryPoint = "ZKFPM_OpenDevice", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr ZKFPM_OpenDevice(int index);

        [DllImport("libzkfp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_CloseDevice(IntPtr handle);

        [DllImport("libzkfp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_GetParameters(IntPtr handle, int code, byte[] paramValue, ref int size);

        [DllImport("libzkfp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_AcquireFingerprint(IntPtr handle, byte[] imgBuffer, int imgSize, byte[] template, ref int templateSize);

        [DllImport("libzkfp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_DBInit(ref IntPtr dbHandle);

        [DllImport("libzkfp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_DBFree(IntPtr dbHandle);

        [DllImport("libzkfp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_DBAdd(IntPtr dbHandle, int fid, byte[] template, int templateLen);

        [DllImport("libzkfp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_DBDel(IntPtr dbHandle, int fid);

        [DllImport("libzkfp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_DBClear(IntPtr dbHandle);

        [DllImport("libzkfp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_DBMatch(IntPtr dbHandle, byte[] template, int templateLen, ref int FID, ref int score);

        [DllImport("libzkfp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_DBIdentify(IntPtr dbHandle, byte[] template, int templateLen, ref int FID, ref int score);

        [DllImport("libzkfp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_DBCount(IntPtr dbHandle);

        [DllImport("libzkfp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_ExtractFromImage(IntPtr handle, string fileName, int DPI, byte[] template, ref int templateSize);

        [DllImport("libzkfp.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ZKFPM_GenRegTemplate(IntPtr handle, byte[] temp1, byte[] temp2, byte[] temp3, byte[] regTemp, ref int regTempLen);

        #endregion

        /// <summary>
        /// Initialize the ZKTeco fingerprint scanner SDK
        /// </summary>
        public async Task<bool> InitializeAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    System.Diagnostics.Debug.WriteLine("=== ZKTeco SDK Initialization ===");
                    System.Diagnostics.Debug.WriteLine($"Current directory: {System.IO.Directory.GetCurrentDirectory()}");
                    System.Diagnostics.Debug.WriteLine($"AppDomain base: {AppDomain.CurrentDomain.BaseDirectory}");
                    
                    // Check if DLL exists
                    string dllPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bin", "libzkfp.dll");
                    System.Diagnostics.Debug.WriteLine($"Checking for DLL at: {dllPath}");
                    System.Diagnostics.Debug.WriteLine($"DLL exists: {System.IO.File.Exists(dllPath)}");

                    System.Diagnostics.Debug.WriteLine("Calling ZKFPM_Init()...");
                    int result = ZKFPM_Init();
                    System.Diagnostics.Debug.WriteLine($"ZKFPM_Init() returned: {result}");
                    
                    if (result != ZKFP_ERR_OK)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to initialize ZKTeco SDK: Error code {result}");
                        return false;
                    }

                    // NOTE: We're skipping ZKFPM_DBInit() because we're using SQL Server for storage
                    // The DB functions are for in-memory template matching, which we don't need
                    System.Diagnostics.Debug.WriteLine("Skipping ZKFPM_DBInit() - using SQL Server for template storage");

                    _isInitialized = true;
                    System.Diagnostics.Debug.WriteLine("=== ZKTeco SDK Initialized Successfully ===");
                    return true;
                }
                catch (DllNotFoundException dllEx)
                {
                    System.Diagnostics.Debug.WriteLine($"DLL NOT FOUND: {dllEx.Message}");
                    System.Diagnostics.Debug.WriteLine($"Stack: {dllEx.StackTrace}");
                    return false;
                }
                catch (BadImageFormatException imgEx)
                {
                    System.Diagnostics.Debug.WriteLine($"BAD IMAGE FORMAT (x86/x64 mismatch): {imgEx.Message}");
                    System.Diagnostics.Debug.WriteLine($"Stack: {imgEx.StackTrace}");
                    return false;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"EXCEPTION during initialization: {ex.GetType().Name}");
                    System.Diagnostics.Debug.WriteLine($"Message: {ex.Message}");
                    System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
                    if (ex.InnerException != null)
                    {
                        System.Diagnostics.Debug.WriteLine($"Inner Exception: {ex.InnerException.Message}");
                    }
                    return false;
                }
            });
        }

        /// <summary>
        /// Get the number of connected devices
        /// </summary>
        public int GetDeviceCount()
        {
            try
            {
                return ZKFPM_GetDeviceCount();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to get device count: {ex.Message}");
                return 0;
            }
        }

        /// <summary>
        /// Open connection to the ZKTeco device
        /// </summary>
        public async Task<bool> OpenDeviceAsync(int deviceIndex = 0)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!_isInitialized)
                    {
                        System.Diagnostics.Debug.WriteLine("SDK not initialized. Call InitializeAsync first");
                        return false;
                    }

                    int deviceCount = GetDeviceCount();
                    System.Diagnostics.Debug.WriteLine($"Found {deviceCount} ZKTeco device(s)");

                    if (deviceCount == 0)
                    {
                        System.Diagnostics.Debug.WriteLine("No ZKTeco device found");
                        return false;
                    }

                    _deviceHandle = ZKFPM_OpenDevice(deviceIndex);
                    if (_deviceHandle == IntPtr.Zero)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to open ZKTeco device at index {deviceIndex}");
                        return false;
                    }

                    System.Diagnostics.Debug.WriteLine($"ZKTeco device opened successfully (Handle: {_deviceHandle})");
                    return true;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to open ZKTeco device: {ex.Message}");
                    return false;
                }
            });
        }

        /// <summary>
        /// Capture fingerprint and extract template
        /// </summary>
        public async Task<byte[]> CaptureFingerprintAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (_deviceHandle == IntPtr.Zero)
                    {
                        System.Diagnostics.Debug.WriteLine("Device not opened");
                        return null;
                    }

                    System.Diagnostics.Debug.WriteLine("Waiting for finger placement...");

                    // Allocate buffers
                    byte[] imgBuffer = new byte[73728]; // 256 * 288 typical size
                    byte[] template = new byte[TEMPLATE_SIZE];
                    int templateSize = TEMPLATE_SIZE;

                    // Capture fingerprint and extract template
                    int result = ZKFPM_AcquireFingerprint(_deviceHandle, imgBuffer, imgBuffer.Length, template, ref templateSize);
                    
                    if (result != ZKFP_ERR_OK)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to capture fingerprint: Error code {result}");
                        return null;
                    }

                    // Trim template to actual size
                    byte[] trimmedTemplate = new byte[templateSize];
                    Array.Copy(template, trimmedTemplate, templateSize);

                    System.Diagnostics.Debug.WriteLine($"Fingerprint captured successfully (Template size: {templateSize} bytes)");
                    return trimmedTemplate;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to capture fingerprint: {ex.Message}");
                    return null;
                }
            });
        }

        /// <summary>
        /// Match two fingerprint templates using 1:1 verification
        /// </summary>
        public async Task<(bool matched, int score)> MatchTemplatesAsync(byte[] template1, byte[] template2)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (_dbHandle == IntPtr.Zero)
                    {
                        System.Diagnostics.Debug.WriteLine("Database not initialized");
                        return (false, 0);
                    }

                    // Clear the database
                    ZKFPM_DBClear(_dbHandle);

                    // Add first template to database with FID = 1
                    int result = ZKFPM_DBAdd(_dbHandle, 1, template1, template1.Length);
                    if (result != ZKFP_ERR_OK)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to add template to database: Error code {result}");
                        return (false, 0);
                    }

                    // Match second template against the database
                    int matchedFID = 0;
                    int score = 0;
                    result = ZKFPM_DBMatch(_dbHandle, template2, template2.Length, ref matchedFID, ref score);

                    // Clear the database after matching
                    ZKFPM_DBClear(_dbHandle);

                    bool matched = (result == ZKFP_ERR_OK && matchedFID == 1);
                    System.Diagnostics.Debug.WriteLine($"Template matching result: {matched}, Score: {score}");

                    return (matched, score);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to match templates: {ex.Message}");
                    return (false, 0);
                }
            });
        }

        /// <summary>
        /// Enroll fingerprint for a senior citizen
        /// Captures fingerprint 3 times and generates registration template
        /// </summary>
        public async Task<byte[]> EnrollFingerprintAsync()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("Starting fingerprint enrollment process...");

                // Capture three fingerprint samples
                System.Diagnostics.Debug.WriteLine("Place finger on scanner (1st capture)...");
                var template1 = await CaptureFingerprintAsync();
                if (template1 == null)
                {
                    System.Diagnostics.Debug.WriteLine("First fingerprint capture failed");
                    return null;
                }

                await Task.Delay(1500); // Wait for finger removal

                System.Diagnostics.Debug.WriteLine("Remove and place finger again (2nd capture)...");
                var template2 = await CaptureFingerprintAsync();
                if (template2 == null)
                {
                    System.Diagnostics.Debug.WriteLine("Second fingerprint capture failed");
                    return null;
                }

                await Task.Delay(1500); // Wait for finger removal

                System.Diagnostics.Debug.WriteLine("Remove and place finger again (3rd capture)...");
                var template3 = await CaptureFingerprintAsync();
                if (template3 == null)
                {
                    System.Diagnostics.Debug.WriteLine("Third fingerprint capture failed");
                    return null;
                }

                // Generate registration template from the three captures
                return await Task.Run(() =>
                {
                    try
                    {
                        byte[] regTemplate = new byte[TEMPLATE_SIZE];
                        int regTemplateLen = TEMPLATE_SIZE;

                        int result = ZKFPM_GenRegTemplate(_deviceHandle, template1, template2, template3, regTemplate, ref regTemplateLen);
                        if (result != ZKFP_ERR_OK)
                        {
                            System.Diagnostics.Debug.WriteLine($"Failed to generate registration template: Error code {result}");
                            return null;
                        }

                        // Trim template to actual size
                        byte[] trimmedRegTemplate = new byte[regTemplateLen];
                        Array.Copy(regTemplate, trimmedRegTemplate, regTemplateLen);

                        System.Diagnostics.Debug.WriteLine($"Enrollment successful (Registration template size: {regTemplateLen} bytes)");
                        return trimmedRegTemplate;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to generate registration template: {ex.Message}");
                        return null;
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Enrollment process failed: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Verify fingerprint against a stored template
        /// </summary>
        public async Task<(bool verified, int score)> VerifyFingerprintAsync(byte[] storedTemplate)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("Place finger on scanner for verification...");

                var capturedTemplate = await CaptureFingerprintAsync();
                if (capturedTemplate == null)
                {
                    System.Diagnostics.Debug.WriteLine("Failed to capture fingerprint for verification");
                    return (false, 0);
                }

                var (matched, score) = await MatchTemplatesAsync(capturedTemplate, storedTemplate);
                System.Diagnostics.Debug.WriteLine($"Verification result: {matched}, Score: {score}");

                return (matched, score);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Verification process failed: {ex.Message}");
                return (false, 0);
            }
        }

        /// <summary>
        /// Identify fingerprint against multiple stored templates (1:N matching)
        /// </summary>
        public async Task<(bool identified, int fingerId, int score)> IdentifyFingerprintAsync(byte[] capturedTemplate, System.Collections.Generic.Dictionary<int, byte[]> templates)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (_dbHandle == IntPtr.Zero)
                    {
                        System.Diagnostics.Debug.WriteLine("Database not initialized");
                        return (false, 0, 0);
                    }

                    // Clear the database
                    ZKFPM_DBClear(_dbHandle);

                    // Add all templates to database
                    foreach (var kvp in templates)
                    {
                        int result = ZKFPM_DBAdd(_dbHandle, kvp.Key, kvp.Value, kvp.Value.Length);
                        if (result != ZKFP_ERR_OK)
                        {
                            System.Diagnostics.Debug.WriteLine($"Failed to add template {kvp.Key} to database: Error code {result}");
                        }
                    }

                    // Identify the captured template
                    int matchedFID = 0;
                    int score = 0;
                    int identifyResult = ZKFPM_DBIdentify(_dbHandle, capturedTemplate, capturedTemplate.Length, ref matchedFID, ref score);

                    // Clear the database after identification
                    ZKFPM_DBClear(_dbHandle);

                    bool identified = (identifyResult == ZKFP_ERR_OK);
                    System.Diagnostics.Debug.WriteLine($"Identification result: {identified}, Matched FID: {matchedFID}, Score: {score}");

                    return (identified, matchedFID, score);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to identify fingerprint: {ex.Message}");
                    return (false, 0, 0);
                }
            });
        }

        /// <summary>
        /// Close device connection
        /// </summary>
        public void CloseDevice()
        {
            try
            {
                if (_deviceHandle != IntPtr.Zero)
                {
                    ZKFPM_CloseDevice(_deviceHandle);
                    _deviceHandle = IntPtr.Zero;
                    System.Diagnostics.Debug.WriteLine("ZKTeco device closed");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to close ZKTeco device: {ex.Message}");
            }
        }

        /// <summary>
        /// Dispose and cleanup
        /// </summary>
        public void Dispose()
        {
            CloseDevice();

            try
            {
                if (_dbHandle != IntPtr.Zero)
                {
                    ZKFPM_DBFree(_dbHandle);
                    _dbHandle = IntPtr.Zero;
                }

                if (_isInitialized)
                {
                    ZKFPM_Terminate();
                    _isInitialized = false;
                    System.Diagnostics.Debug.WriteLine("ZKTeco SDK terminated");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Disposal error: {ex.Message}");
            }
        }
    }
}
