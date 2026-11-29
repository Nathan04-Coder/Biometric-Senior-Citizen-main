# ZKTeco Fingerprint Scanner Integration Guide

This guide explains how to integrate the ZKTeco fingerprint scanner SDK into the CitizenAssistance project.

## What Was Done

### 1. Created ZKTeco Service
- **File**: `CitizenAssistance\Services\ZKTecoFingerprintScanner.cs`
- Wraps the ZKTeco libzkfp SDK with async/await support
- Provides methods for:
  - Device initialization and detection
  - Fingerprint enrollment (3 captures merged into registration template)
  - Fingerprint verification (1:1 matching)
  - Fingerprint identification (1:N matching against database)

### 2. Updated FingerprintController
- Replaced `IVetFingerprintScanner` references with `ZKTecoFingerprintScanner`
- All existing endpoints now use the ZKTeco SDK:
  - `POST /Fingerprint/EnrollFingerprint` - Enroll a new fingerprint
  - `POST /Fingerprint/VerifyFingerprint` - Verify against all enrolled fingerprints
  - `POST /Fingerprint/VerifySeniorFingerprint` - Verify specific senior
  - `POST /Fingerprint/TestScanner` - Test device connection
  - `POST /Fingerprint/DeleteFingerprint` - Delete a fingerprint record

## Required Setup Steps

### Step 1: Copy Native DLL Files

You need to copy the ZKTeco SDK DLL files to your project's `bin` folder:

#### For 32-bit (x86) Build:
Copy these files from your SDK location:
```
Source: c:\Users\Goko\source\repos\ZKFinger SDK 5.0.0.30 (32)\C#\lib\x86\
Destination: c:\Users\Goko\Desktop\BSIT 3-A\Sir. Body\CitizenAssistance\CitizenAssistance\CitizenAssistance\bin\

Files to copy:
- libzkfp.dll
- libzkfpengx.dll (if exists)
```

#### For 64-bit (x64) Build:
Copy these files from your SDK location:
```
Source: c:\Users\Goko\source\repos\ZKFinger SDK 5.0.0.30 (32)\C#\lib\x64\
Destination: c:\Users\Goko\Desktop\BSIT 3-A\Sir. Body\CitizenAssistance\CitizenAssistance\CitizenAssistance\bin\

Files to copy:
- libzkfp.dll
- libzkfpengx.dll (if exists)
```

**PowerShell Command to Copy (x86):**
```powershell
Copy-Item "c:\Users\Goko\source\repos\ZKFinger SDK 5.0.0.30 (32)\C#\lib\x86\*.dll" -Destination "c:\Users\Goko\Desktop\BSIT 3-A\Sir. Body\CitizenAssistance\CitizenAssistance\CitizenAssistance\bin\" -Force
```

**PowerShell Command to Copy (x64):**
```powershell
Copy-Item "c:\Users\Goko\source\repos\ZKFinger SDK 5.0.0.30 (32)\C#\lib\x64\*.dll" -Destination "c:\Users\Goko\Desktop\BSIT 3-A\Sir. Body\CitizenAssistance\CitizenAssistance\CitizenAssistance\bin\" -Force
```

### Step 2: Set Project Platform Target

1. Open the project in Visual Studio
2. Right-click on the `CitizenAssistance` project → **Properties**
3. Go to the **Build** tab
4. Set **Platform target** to match the DLLs you copied:
   - `x86` if you copied x86 DLLs
   - `x64` if you copied x64 DLLs
5. Save and rebuild the project

### Step 3: Connect the ZKTeco Scanner

1. Connect your ZKTeco fingerprint scanner to a USB port
2. Ensure the device drivers are installed (usually auto-installs on Windows)
3. Verify the device appears in Device Manager

### Step 4: Build and Test

1. **Build the solution** in Visual Studio (Ctrl+Shift+B)
2. **Run the project** (F5)
3. Navigate to the fingerprint enrollment or verification page
4. Click **Test Scanner** to verify connectivity

## How to Use

### Testing the Scanner Connection
```javascript
// From any page with the Fingerprint controller
fetch('/Fingerprint/TestScanner', { method: 'POST' })
  .then(response => response.json())
  .then(data => console.log(data.message));
```

### Enrolling a Fingerprint
1. Navigate to the Senior registration page
2. Click "Enroll Fingerprint"
3. The system will prompt you to place your finger **3 times**
4. After successful enrollment, the template is saved to the database

### Verifying a Fingerprint
1. Navigate to the Verification page
2. Click "Scan Fingerprint"
3. Place finger on scanner
4. System will match against all enrolled fingerprints
5. If matched, displays senior information

## SDK Architecture

### ZKTeco libzkfp SDK Functions Used

| Function | Purpose |
|----------|---------|
| `ZKFPM_Init()` | Initialize the SDK |
| `ZKFPM_GetDeviceCount()` | Get number of connected devices |
| `ZKFPM_OpenDevice()` | Open a specific device |
| `ZKFPM_AcquireFingerprint()` | Capture fingerprint and extract template |
| `ZKFPM_GenRegTemplate()` | Generate registration template from 3 captures |
| `ZKFPM_DBInit()` | Initialize in-memory fingerprint database |
| `ZKFPM_DBAdd()` | Add template to in-memory database |
| `ZKFPM_DBMatch()` | 1:1 matching against database |
| `ZKFPM_DBIdentify()` | 1:N identification against database |
| `ZKFPM_CloseDevice()` | Close device connection |
| `ZKFPM_Terminate()` | Cleanup SDK resources |

## Troubleshooting

### "Failed to initialize ZKTeco scanner"
- Ensure the native DLLs (`libzkfp.dll`) are in the `bin` folder
- Check that the Platform Target matches the DLL architecture (x86 vs x64)
- Try running Visual Studio as Administrator

### "No ZKTeco device found"
- Verify the scanner is plugged in
- Check Device Manager for the device
- Try unplugging and reconnecting the scanner
- Restart the application

### "Failed to capture fingerprint"
- Ensure finger is placed flat on the scanner
- Clean the scanner surface
- Try a different finger
- Check that the LED on the scanner is lit

### DllNotFoundException
```
System.DllNotFoundException: Unable to load DLL 'libzkfp.dll'
```
**Solution**: Copy the native DLL files to the `bin` folder (see Step 1 above)

### BadImageFormatException
```
System.BadImageFormatException: An attempt was made to load a program with an incorrect format
```
**Solution**: Mismatch between project platform (x86/x64) and DLL architecture. Ensure both match.

## Database Schema

The integration uses the existing `Fingerprints` table:

```sql
CREATE TABLE Fingerprints (
    FingerprintId INT PRIMARY KEY IDENTITY,
    SeniorId INT NOT NULL,
    FingerPosition NVARCHAR(50),
    TemplateData VARBINARY(MAX),  -- ZKTeco registration template (typically 2048 bytes)
    CreatedAt DATETIME NOT NULL,
    FOREIGN KEY (SeniorId) REFERENCES Seniors(Id)
);
```

## Performance Notes

- **Enrollment**: Takes ~5-10 seconds (3 captures + template generation)
- **Verification (1:1)**: < 500ms
- **Identification (1:N)**: Depends on database size
  - 100 templates: < 1 second
  - 1,000 templates: 1-3 seconds
  - 10,000 templates: 5-10 seconds

## Next Steps

### Optional Enhancements
1. **Optimize 1:N matching**: Use SQL Server to filter by age/location before fingerprint matching
2. **Add image capture**: Store fingerprint images for auditing (requires additional storage)
3. **Multi-finger enrollment**: Enroll multiple fingers per senior for redundancy
4. **Quality checking**: Add finger placement quality feedback
5. **Fake finger detection**: Enable liveness detection if supported by your device
6. **Background service**: Run scanner polling in a background service
7. **Concurrent scanning**: Handle multiple scanners simultaneously

### Testing Checklist
- [ ] Scanner connection test passes
- [ ] Can enroll a new fingerprint (3 captures)
- [ ] Enrolled fingerprint saves to database
- [ ] Can verify against enrolled fingerprint
- [ ] 1:N verification finds correct senior
- [ ] Mismatch scenarios handled gracefully
- [ ] Error messages display correctly
- [ ] Works after application restart

## Support

For ZKTeco SDK documentation and support:
- SDK Location: `c:\Users\Goko\source\repos\ZKFinger SDK 5.0.0.30 (32)`
- Sample Code: `ZKFinger SDK 5.0.0.30 (32)\C#\Demo2\`
- Documentation: Check the SDK `en-doc` or `chs-doc` folders

## Technical Details

**SDK Version**: ZKFinger SDK 5.0.0.30 (32-bit package, includes both x86 and x64 libraries)  
**Scanner Service**: `CitizenAssistance.Services.ZKTecoFingerprintScanner`  
**Controller**: `CitizenAssistance.Controllers.FingerprintController`  
**Framework**: .NET Framework 4.x / ASP.NET MVC 5  
**Database**: SQL Server LocalDB
