using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using libzkfpcsharp;

namespace CitizenAssistance.Services
{
    /// <summary>
    /// Service using libzkfpcsharp managed wrapper (same as C# Demo2)
    /// This is the correct approach for both fingerprint and iVein scanners
    /// </summary>
    public class ZKFPService
    {
        private IntPtr mDevHandle = IntPtr.Zero;
        private IntPtr mDBHandle = IntPtr.Zero;
        private bool _isInitialized = false;
        private int mfpWidth = 0;
        private int mfpHeight = 0;
        private byte[] FPBuffer;
        
        private const int REGISTER_FINGER_COUNT = 3;
        private byte[][] RegTmps = new byte[3][];
        private byte[] RegTmp = new byte[2048];
        private byte[] CapTmp = new byte[2048];
        private int cbCapTmp = 2048;
        private int cbRegTmp = 0;
        
        // Capture thread variables
        private Thread captureThread = null;
        private bool bIsTimeToDie = false;
        private AutoResetEvent captureEvent = new AutoResetEvent(false);
        private byte[] lastCapturedTemplate = null;
        private int lastCapturedSize = 0;

        public ZKFPService()
        {
            Debug.WriteLine("=== ZKFPService Constructor ===");
        }

        /// <summary>
        /// Initialize the SDK (same as Demo's bnInit_Click)
        /// </summary>
        public async Task<(bool success, string message, int deviceCount)> InitializeAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    Debug.WriteLine("=== Initializing ZKFinger SDK (libzkfpcsharp) ===");
                    
                    int ret = zkfp2.Init();
                    Debug.WriteLine($"zkfp2.Init() returned: {ret}");
                    
                    if (ret != zkfperrdef.ZKFP_ERR_OK)
                    {
                        return (false, $"Initialize failed, error code: {ret}", 0);
                    }

                    int nCount = zkfp2.GetDeviceCount();
                    Debug.WriteLine($"zkfp2.GetDeviceCount() returned: {nCount}");
                    
                    if (nCount == 0)
                    {
                        zkfp2.Terminate();
                        return (false, "No device connected! Please check USB connection.", 0);
                    }

                    _isInitialized = true;
                    Debug.WriteLine($"=== SDK Initialized Successfully - Found {nCount} device(s) ===");
                    
                    return (true, $"SDK initialized successfully. Found {nCount} device(s).", nCount);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"ERROR during initialization: {ex.Message}");
                    Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                    return (false, $"Initialization error: {ex.Message}", 0);
                }
            });
        }

        /// <summary>
        /// Open device (same as Demo's bnOpen_Click)
        /// </summary>
        public async Task<(bool success, string message)> OpenDeviceAsync(int deviceIndex = 0)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!_isInitialized)
                    {
                        return (false, "SDK not initialized. Call InitializeAsync first.");
                    }

                    Debug.WriteLine($"=== Opening Device {deviceIndex} ===");
                    
                    mDevHandle = zkfp2.OpenDevice(deviceIndex);
                    Debug.WriteLine($"zkfp2.OpenDevice({deviceIndex}) returned: {mDevHandle}");
                    
                    if (mDevHandle == IntPtr.Zero)
                    {
                        return (false, "Failed to open device. Device may be in use.");
                    }

                    mDBHandle = zkfp2.DBInit();
                    Debug.WriteLine($"zkfp2.DBInit() returned: {mDBHandle}");
                    
                    if (mDBHandle == IntPtr.Zero)
                    {
                        zkfp2.CloseDevice(mDevHandle);
                        mDevHandle = IntPtr.Zero;
                        return (false, "Failed to initialize fingerprint database.");
                    }

                    // Get device parameters
                    byte[] paramValue = new byte[4];
                    int size = 4;
                    zkfp2.GetParameters(mDevHandle, 1, paramValue, ref size);
                    zkfp2.ByteArray2Int(paramValue, ref mfpWidth);
                    
                    size = 4;
                    zkfp2.GetParameters(mDevHandle, 2, paramValue, ref size);
                    zkfp2.ByteArray2Int(paramValue, ref mfpHeight);
                    
                    Debug.WriteLine($"Image dimensions: {mfpWidth}x{mfpHeight}");
                    
                    FPBuffer = new byte[mfpWidth * mfpHeight];
                    
                    // Initialize registration templates
                    for (int i = 0; i < 3; i++)
                    {
                        RegTmps[i] = new byte[2048];
                    }

                    // Start continuous capture thread (like Demo2)
                    Debug.WriteLine("Starting continuous capture thread...");
                    bIsTimeToDie = false;
                    captureThread = new Thread(new ThreadStart(DoCapture));
                    captureThread.IsBackground = true;
                    captureThread.Start();

                    Debug.WriteLine("=== Device Opened Successfully ===");
                    
                    return (true, "Device opened successfully.");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"ERROR opening device: {ex.Message}");
                    Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                    return (false, $"Error opening device: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// Continuous capture thread (same as Demo2)
        /// </summary>
        private void DoCapture()
        {
            Debug.WriteLine("=== Capture thread STARTED ===");
            int captureAttempts = 0;
            
            while (!bIsTimeToDie)
            {
                cbCapTmp = 2048;
                int ret = zkfp2.AcquireFingerprint(mDevHandle, FPBuffer, CapTmp, ref cbCapTmp);
                
                captureAttempts++;
                if (captureAttempts % 50 == 0) // Log every 5 seconds
                {
                    Debug.WriteLine($"Capture thread alive... attempts: {captureAttempts}, last ret: {ret}");
                }
                
                if (ret == zkfp.ZKFP_ERR_OK)
                {
                    Debug.WriteLine($"!!! FINGERPRINT CAPTURED !!! Size: {cbCapTmp} bytes");
                    lock (CapTmp)
                    {
                        lastCapturedTemplate = new byte[cbCapTmp];
                        Array.Copy(CapTmp, lastCapturedTemplate, cbCapTmp);
                        lastCapturedSize = cbCapTmp;
                        captureEvent.Set(); // Signal that we have a capture
                        Debug.WriteLine("Capture event SIGNALED");
                    }
                }
                Thread.Sleep(100);
            }
            Debug.WriteLine("=== Capture thread STOPPED ===");
        }

        /// <summary>
        /// Enroll fingerprint - capture 3 times and merge (same as Demo logic)
        /// </summary>
        public async Task<(bool success, byte[] template, string message)> EnrollFingerprintAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (mDevHandle == IntPtr.Zero)
                    {
                        return (false, null, "Device not opened. Call OpenDeviceAsync first.");
                    }

                    Debug.WriteLine($"=== Starting Enrollment (require {REGISTER_FINGER_COUNT} captures) ===");

                    byte[][] captures = new byte[REGISTER_FINGER_COUNT][];
                    int[] captureSizes = new int[REGISTER_FINGER_COUNT];

                    for (int i = 0; i < REGISTER_FINGER_COUNT; i++)
                    {
                        Debug.WriteLine($"=== Waiting for capture {i + 1}/{REGISTER_FINGER_COUNT} ===");
                        
                        // Wait for capture from background thread (max 30 seconds)
                        Debug.WriteLine($"Calling captureEvent.WaitOne(30000)...");
                        bool captured = captureEvent.WaitOne(30000); // 30 seconds timeout
                        Debug.WriteLine($"captureEvent.WaitOne returned: {captured}");
                        
                        if (!captured)
                        {
                            Debug.WriteLine($"!!! TIMEOUT !!! waiting for capture {i + 1}");
                            return (false, null, $"Timeout waiting for finger {i + 1}. Please place your finger on the scanner.");
                        }
                        
                        // Get the captured template
                        Debug.WriteLine($"Getting captured template from lock...");
                        byte[] tempBuffer;
                        int tempSize;
                        lock (CapTmp)
                        {
                            tempBuffer = new byte[lastCapturedSize];
                            Array.Copy(lastCapturedTemplate, tempBuffer, lastCapturedSize);
                            tempSize = lastCapturedSize;
                        }
                        Debug.WriteLine($"Got template! Size: {tempSize} bytes");
                        
                        Debug.WriteLine($"Capture {i + 1} successful! Template size: {tempSize} bytes");
                        
                        // Check if same finger
                        if (i > 0)
                        {
                            Debug.WriteLine($"Checking if same finger as previous capture...");
                            int matchScore = zkfp2.DBMatch(mDBHandle, tempBuffer, captures[i - 1]);
                            Debug.WriteLine($"Match score: {matchScore}");
                            
                            if (matchScore <= 0)
                            {
                                Debug.WriteLine("Different finger detected! Please use the same finger.");
                                return (false, null, "Please press the SAME finger 3 times for enrollment.");
                            }
                        }
                        
                        captures[i] = new byte[tempSize];
                        Array.Copy(tempBuffer, captures[i], tempSize);
                        captureSizes[i] = tempSize;
                        Debug.WriteLine($"Capture {i + 1} stored successfully");
                        
                        // Wait a bit before next capture
                        Debug.WriteLine($"Waiting 500ms before next capture...");
                        System.Threading.Thread.Sleep(500);
                    }

                    // Merge the 3 templates
                    Debug.WriteLine("Merging 3 templates...");
                    byte[] mergedTemplate = new byte[2048];
                    int mergedSize = 0;
                    
                    int mergeRet = zkfp2.DBMerge(mDBHandle, captures[0], captures[1], captures[2], mergedTemplate, ref mergedSize);
                    Debug.WriteLine($"zkfp2.DBMerge() returned: {mergeRet}, merged size: {mergedSize}");
                    
                    if (mergeRet != zkfp.ZKFP_ERR_OK)
                    {
                        return (false, null, $"Failed to merge templates. Error code: {mergeRet}");
                    }

                    // Resize to actual size
                    byte[] finalTemplate = new byte[mergedSize];
                    Array.Copy(mergedTemplate, finalTemplate, mergedSize);

                    Debug.WriteLine($"=== Enrollment Successful! Final template size: {mergedSize} bytes ===");
                    
                    return (true, finalTemplate, "Enrollment successful!");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"ERROR during enrollment: {ex.Message}");
                    Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                    return (false, null, $"Enrollment error: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// Verify fingerprint against stored template
        /// </summary>
        public async Task<(bool matched, int score, string message)> VerifyFingerprintAsync(byte[] storedTemplate)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (mDevHandle == IntPtr.Zero)
                    {
                        return (false, 0, "Device not opened.");
                    }

                    Debug.WriteLine("=== Starting Verification ===");
                    
                    byte[] tempBuffer = new byte[2048];
                    int tempSize = 2048;
                    int ret;
                    
                    // Wait for finger press (max 10 seconds)
                    int timeout = 0;
                    while (timeout < 10000)
                    {
                        ret = zkfp2.AcquireFingerprint(mDevHandle, FPBuffer, tempBuffer, ref tempSize);
                        
                        if (ret == zkfp.ZKFP_ERR_OK)
                        {
                            Debug.WriteLine($"Fingerprint captured, matching...");
                            
                            int score = zkfp2.DBMatch(mDBHandle, tempBuffer, storedTemplate);
                            Debug.WriteLine($"Match score: {score}");
                            
                            if (score > 0)
                            {
                                return (true, score, $"Match successful! Score: {score}");
                            }
                            else
                            {
                                return (false, score, "Fingerprint does not match.");
                            }
                        }
                        
                        System.Threading.Thread.Sleep(100);
                        timeout += 100;
                    }
                    
                    return (false, 0, "Timeout waiting for fingerprint.");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"ERROR during verification: {ex.Message}");
                    return (false, 0, $"Verification error: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// Capture a single fingerprint template (for verification/identification)
        /// </summary>
        public async Task<(bool success, byte[] template)> CaptureSingleFingerprintAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    Debug.WriteLine("=== Capturing single fingerprint ===");
                    
                    // Wait for capture event (max 30 seconds)
                    bool captured = captureEvent.WaitOne(30000);
                    
                    if (!captured)
                    {
                        Debug.WriteLine("Timeout waiting for fingerprint");
                        return (false, null);
                    }
                    
                    // Get the captured template
                    byte[] template;
                    lock (CapTmp)
                    {
                        template = new byte[lastCapturedSize];
                        Array.Copy(lastCapturedTemplate, template, lastCapturedSize);
                    }
                    
                    Debug.WriteLine($"Single fingerprint captured! Size: {template.Length}");
                    return (true, template);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"ERROR capturing single fingerprint: {ex.Message}");
                    return (false, null);
                }
            });
        }

        /// <summary>
        /// Match two fingerprint templates
        /// </summary>
        public async Task<(bool matched, int score)> MatchTemplatesAsync(byte[] template1, byte[] template2)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (template1 == null || template2 == null)
                    {
                        Debug.WriteLine("Cannot match: one or both templates are null");
                        return (false, 0);
                    }
                    
                    int score = zkfp2.DBMatch(mDBHandle, template1, template2);
                    Debug.WriteLine($"Template match score: {score}");
                    
                    // Score > 0 means match (higher is better)
                    bool matched = score > 0;
                    return (matched, score);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"ERROR during template matching: {ex.Message}");
                    return (false, 0);
                }
            });
        }

        /// <summary>
        /// Clean up resources
        /// </summary>
        public void Dispose()
        {
            try
            {
                Debug.WriteLine("=== Disposing ZKFPService ===");

                // Stop capture thread
                if (captureThread != null && captureThread.IsAlive)
                {
                    bIsTimeToDie = true;
                    captureThread.Join(1000); // Wait max 1 second
                    Debug.WriteLine("Capture thread stopped");
                }

                if (mDBHandle != IntPtr.Zero)
                {
                    zkfp2.DBFree(mDBHandle);
                    mDBHandle = IntPtr.Zero;
                    Debug.WriteLine("Database freed");
                }

                if (mDevHandle != IntPtr.Zero)
                {
                    zkfp2.CloseDevice(mDevHandle);
                    mDevHandle = IntPtr.Zero;
                    Debug.WriteLine("Device closed");
                }

                if (_isInitialized)
                {
                    zkfp2.Terminate();
                    _isInitialized = false;
                    Debug.WriteLine("SDK terminated");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error during disposal: {ex.Message}");
            }
        }
    }
}
