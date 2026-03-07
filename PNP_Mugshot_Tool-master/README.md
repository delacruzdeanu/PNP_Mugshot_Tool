# PNP Mugshot Tool

## Project Overview

PNP Mugshot Tool is a Windows desktop application for capturing and managing mugshot photographs and fingerprint records. It supports:

- Live camera capture for front, side-left, side-right, and whole-body portrait shots
- Personal information form with fingerprint capture (10-finger or 4-slot layout)
- Fingerprint scanning via the DigitalPersona SDK, with WinBio fallback available only when explicitly enabled in configuration
- Local storage of suspects and personal info with PNG images and JSON metadata

## System Requirements

- Windows 10/11 (64-bit recommended)
- .NET Framework 4.7.2
- Visual Studio 2019 or 2022 (for building) or MSBuild 15.0+

## Required Hardware

- **Webcam** – Any DirectShow-compatible USB or built-in camera for mugshot capture
- **Fingerprint scanner (optional)** – DigitalPersona U.are.U 4500 for real fingerprint capture. Without the official SDK/runtime, fingerprint scanning is unavailable and the app will not use WinBio unless explicitly enabled.

## Required Libraries / Dependencies

### NuGet Packages (restored automatically)

- AForge 2.2.5
- AForge.Video 2.2.5
- AForge.Video.DirectShow 2.2.5

### Optional (fingerprint capture)

- **DigitalPersona One Touch for Windows SDK** – Required for native U.are.U scanner support. Install to one of the paths already checked by the project:
  - `C:\Program Files\DigitalPersona\Bin\DotNet\`
  - `C:\Program Files (x86)\DigitalPersona\Bin\DotNet\`
  - `C:\Program Files\HID Global\DigitalPersona\Bin\DotNet\`
  - `C:\Program Files (x86)\HID Global\DigitalPersona\Bin\DotNet\`
- **HID DigitalPersona 4500 WBF (Hello) Driver** – Only needed if you intentionally enable WinBio fallback in `App.config`.

## Installation Steps

1. **Install .NET Framework 4.7.2**
   - Download from [Microsoft .NET Framework](https://dotnet.microsoft.com/download/dotnet-framework/net472) if not already installed.

2. **Clone or extract the repository**
   ```text
   PNP_Mugshot_Tool-master/
   ├── PNP_Mugshot/
   ├── PNP_Mugshot.Tests/
   └── ...
   ```

3. **Restore NuGet packages**
   - Open the solution in Visual Studio and let it restore packages, or run:
   ```powershell
   nuget restore PNP_Mugshot_Tool.slnx
   ```
   - Or build from Visual Studio; packages will restore automatically.

4. **Install DigitalPersona SDK (required for real fingerprint capture)**
   - Download and install the official SDK/runtime from HID Global / DigitalPersona.
   - Ensure `DPFPDevNET.dll` and `DPFPShrNET.dll` are in a recognized path (see csproj for searched locations).

5. **Configure App.config (optional)**
   - Edit `PNP_Mugshot/App.config` to set paths and timeouts:
   ```xml
   <appSettings>
     <add key="DefaultStoragePath" value="" />
     <add key="DefaultPersonalInfoPath" value="" />
     <add key="FingerprintScanTimeoutMs" value="30000" />
     <add key="MaxFingerprintFileSizeBytes" value="2097152" />
     <add key="CameraStopTimeoutMs" value="2000" />
     <add key="StubFingerprintScanDelayMs" value="2000" />
     <add key="EnableWinBioFallback" value="false" />
   </appSettings>
   ```
   - Empty path values use default user profile folders.
   - Leave `EnableWinBioFallback` set to `false` to keep the app on the SDK-first path.

6. **Build the project**
   - In Visual Studio: Build > Build Solution.
   - From command line:
   ```powershell
   MSBuild PNP_Mugshot\PNP_Mugshot.csproj /p:Configuration=Release
   ```

## Running the Application

1. Run `PNP_Mugshot.exe` from `PNP_Mugshot\bin\Release\` or `bin\Debug\`.
2. Or press F5 in Visual Studio to run with debugging.
3. Select a camera from the dropdown, capture mugshots, fill personal info, refresh the scanner list, choose the DigitalPersona reader, then scan and save.

## Project Structure

```text
PNP_Mugshot/
├── Config/
│   └── AppConfig.cs          # Configuration from App.config
├── Constants.cs              # Application constants and UI strings
├── Models/
│   ├── CaptureSession.cs     # Mugshot slot state
│   ├── FingerprintData.cs    # Single fingerprint data
│   ├── FingerprintSession.cs # Fingerprint slots
│   ├── FingerprintType.cs    # Finger enum and helpers
│   ├── PersonInfo.cs         # Personal info fields
│   └── ShotType.cs           # Mugshot shot types
├── Services/
│   ├── CameraService.cs      # AForge video capture
│   ├── DigitalPersonaFingerprintService.cs  # DP SDK (optional)
│   ├── FingerprintService.cs # Stub fingerprint service
│   ├── ICameraService.cs
│   ├── IFingerprintService.cs
│   ├── StorageService.cs     # File and folder storage
│   └── WinBioFingerprintService.cs  # Windows Biometric Framework
├── UI/
│   ├── CaptureConfirmForm.cs
│   ├── FingerprintPlaceholderControl.cs
│   ├── ImageEditorForm.cs
│   └── PersonalInfoPanel.cs
├── Utils/
│   ├── FileNameSanitizer.cs
│   └── ImageUtils.cs
├── SAMS.cs                   # Main form
├── Program.cs
└── App.config
```

## Troubleshooting

### Missing AForge dependencies

**Symptom:** Build fails with missing AForge references.

**Fix:** Restore NuGet packages. In Visual Studio: right-click solution > Restore NuGet Packages. From command line: `nuget restore` or `dotnet restore` (if using SDK-style csproj).

### Fingerprint scanner not detected

**Symptom:** The scanner list is empty or scan immediately fails before the reader starts capturing.

**Fix:**
- Install the official DigitalPersona SDK/runtime and verify `DPFPDevNET.dll` exists in one of the recognized SDK paths.
- Rebuild the project after installing the SDK so the DigitalPersona service is compiled in.
- Restart the application after connecting the scanner.

### Scan failed error 0x80070057 (Windows Biometric)

**Symptom:** "Windows biometric could not open fingerprint session" or similar.

**Fix:** Leave `EnableWinBioFallback` set to `false` and use the DigitalPersona SDK path instead. Enable WinBio only if you intentionally want that fallback and have verified it works on the target machine.

### Camera not found

**Symptom:** "No webcam found" message.

**Fix:** Connect a USB camera or enable the built-in camera. Ensure DirectShow drivers are installed. Try a different USB port.

### Save path permissions

**Symptom:** Save fails with access denied.

**Fix:** Default save path is `%USERPROFILE%\MugshotApp\Suspects`. Ensure the user has write access. Use "Change Storage Path" to select a writable folder.
