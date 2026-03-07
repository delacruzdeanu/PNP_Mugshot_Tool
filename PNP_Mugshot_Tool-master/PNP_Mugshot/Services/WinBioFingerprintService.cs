using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using PNP_Mugshot.Models;

namespace PNP_Mugshot.Services
{
    public class WinBioFingerprintService : IFingerprintService
    {
        private uint _sessionHandle;
        private bool _hasActiveSession;
        private bool _disposed;
        private CancellationTokenSource _timeoutCts;
        private readonly object _lock = new object();

        public bool IsScanning
        {
            get { lock (_lock) { return _hasActiveSession; } }
        }

        public List<FingerprintDeviceInfo> ListDevices()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(WinBioFingerprintService));

            var devices = new List<FingerprintDeviceInfo>();
            IntPtr schemaArrayPtr;
            IntPtr countPtr;

            int hr = NativeMethods.WinBioEnumBiometricUnits(
                NativeMethods.WINBIO_TYPE_FINGERPRINT, out schemaArrayPtr, out countPtr);

            if (hr != NativeMethods.S_OK)
            {
                Debug.WriteLine($"[WinBio] EnumBiometricUnits failed: 0x{hr:X8}");
                return devices;
            }

            try
            {
                int count = countPtr.ToInt32();
                int structSize = Marshal.SizeOf(typeof(NativeMethods.WINBIO_UNIT_SCHEMA));

                for (int i = 0; i < count; i++)
                {
                    IntPtr current = IntPtr.Add(schemaArrayPtr, i * structSize);
                    var schema = (NativeMethods.WINBIO_UNIT_SCHEMA)
                        Marshal.PtrToStructure(current, typeof(NativeMethods.WINBIO_UNIT_SCHEMA));

                    string name = !string.IsNullOrWhiteSpace(schema.Description)
                        ? schema.Description
                        : !string.IsNullOrWhiteSpace(schema.Manufacturer)
                            ? schema.Manufacturer + " " + schema.Model
                            : schema.DeviceInstanceId;

                    devices.Add(new FingerprintDeviceInfo
                    {
                        DeviceId = schema.UnitId.ToString(),
                        Name = name
                    });

                    Debug.WriteLine(
                        $"[WinBio] Device found: UnitId={schema.UnitId}, " +
                        $"Desc='{schema.Description}', Mfr='{schema.Manufacturer}', " +
                        $"Model='{schema.Model}', SN='{schema.SerialNumber}'");
                }
            }
            finally
            {
                NativeMethods.WinBioFree(schemaArrayPtr);
            }

            if (devices.Count == 0)
                Debug.WriteLine("[WinBio] No fingerprint readers detected.");

            return devices;
        }

        public async Task<FingerprintScanResult> StartScanAsync(string deviceId)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(WinBioFingerprintService));

            CancelScan();

            uint sessionHandle;
            bool useSpecificUnit = uint.TryParse(deviceId, out uint selectedUnitId);
            IntPtr unitArrayPtr = IntPtr.Zero;
            IntPtr unitCount = IntPtr.Zero;
            GCHandle pinnedUnitArray = default(GCHandle);

            if (useSpecificUnit)
            {
                var units = new[] { selectedUnitId };
                pinnedUnitArray = GCHandle.Alloc(units, GCHandleType.Pinned);
                unitArrayPtr = pinnedUnitArray.AddrOfPinnedObject();
                unitCount = (IntPtr)1;
            }

            int hr;
            try
            {
                hr = NativeMethods.WinBioOpenSession(
                    NativeMethods.WINBIO_TYPE_FINGERPRINT,
                    NativeMethods.WINBIO_POOL_SYSTEM,
                    NativeMethods.WINBIO_FLAG_DEFAULT,
                    unitArrayPtr,
                    unitCount,
                    IntPtr.Zero,
                    out sessionHandle);

                if (hr != NativeMethods.S_OK)
                    throw new InvalidOperationException(
                        $"Could not open fingerprint session. Error: 0x{hr:X8}");
            }
            finally
            {
                if (pinnedUnitArray.IsAllocated)
                    pinnedUnitArray.Free();
            }

            lock (_lock)
            {
                _sessionHandle = sessionHandle;
                _hasActiveSession = true;
            }

            Debug.WriteLine($"[WinBio] Session opened (handle={sessionHandle}). Place finger on reader...");

            _timeoutCts = new CancellationTokenSource();
            var cts = _timeoutCts;
            var _ = Task.Delay(Constants.FingerprintScanTimeoutMs, cts.Token).ContinueWith(t =>
            {
                if (!t.IsCanceled)
                {
                    Debug.WriteLine("[WinBio] Capture timed out");
                    NativeMethods.WinBioCancel(sessionHandle);
                }
            }, TaskScheduler.Default);

            try
            {
                var result = await Task.Run(() => CaptureFingerprint(sessionHandle));
                return result;
            }
            finally
            {
                cts.Cancel();
                cts.Dispose();
                CloseSession(sessionHandle);
            }
        }

        public void CancelScan()
        {
            uint handle;
            lock (_lock)
            {
                if (!_hasActiveSession) return;
                handle = _sessionHandle;
            }

            Debug.WriteLine("[WinBio] CancelScan called");
            _timeoutCts?.Cancel();
            NativeMethods.WinBioCancel(handle);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            CancelScan();
            lock (_lock)
            {
                if (_hasActiveSession)
                {
                    NativeMethods.WinBioCloseSession(_sessionHandle);
                    _hasActiveSession = false;
                }
            }
        }

        private FingerprintScanResult CaptureFingerprint(uint sessionHandle)
        {
            uint unitId;
            IntPtr samplePtr;
            IntPtr sampleSize;
            uint rejectDetail;

            var attempts = new[]
            {
                new { Purpose = NativeMethods.WINBIO_PURPOSE_VERIFY,                       Flags = NativeMethods.WINBIO_DATA_FLAG_RAW,          Label = "VERIFY+RAW" },
                new { Purpose = NativeMethods.WINBIO_PURPOSE_ENROLL_FOR_VERIFICATION,       Flags = NativeMethods.WINBIO_DATA_FLAG_RAW,          Label = "ENROLL_VERIFY+RAW" },
                new { Purpose = NativeMethods.WINBIO_PURPOSE_VERIFY,                       Flags = NativeMethods.WINBIO_DATA_FLAG_INTERMEDIATE,  Label = "VERIFY+INTERMEDIATE" },
                new { Purpose = NativeMethods.WINBIO_NO_PURPOSE_AVAILABLE,                 Flags = NativeMethods.WINBIO_DATA_FLAG_RAW,          Label = "NO_PURPOSE+RAW" },
            };

            int hr = NativeMethods.E_INVALIDARG;
            samplePtr = IntPtr.Zero;
            sampleSize = IntPtr.Zero;
            unitId = 0;
            rejectDetail = 0;

            foreach (var attempt in attempts)
            {
                hr = NativeMethods.WinBioCaptureSample(
                    sessionHandle,
                    attempt.Purpose,
                    attempt.Flags,
                    out unitId,
                    out samplePtr,
                    out sampleSize,
                    out rejectDetail);

                Debug.WriteLine($"[WinBio] CaptureSample({attempt.Label}): hr=0x{hr:X8}");

                if (hr != NativeMethods.E_INVALIDARG)
                    break;
            }

            if (hr == NativeMethods.WINBIO_E_CANCELED)
                throw new TimeoutException(
                    "Fingerprint scan timed out or was cancelled. Place your finger firmly on the reader and try again.");

            if (hr == NativeMethods.WINBIO_E_BAD_CAPTURE)
                throw new InvalidOperationException(
                    "Poor capture quality: " + GetRejectDetailMessage(rejectDetail) +
                    ". Please try again.");

            if (hr != NativeMethods.S_OK)
                throw new InvalidOperationException(
                    $"Fingerprint capture failed (0x{hr:X8}). Reject: 0x{rejectDetail:X8}");

            try
            {
                int size = sampleSize.ToInt32();
                byte[] birData = new byte[size];
                Marshal.Copy(samplePtr, birData, 0, size);

                Debug.WriteLine($"[WinBio] Capture OK. BIR size={size} bytes, unitId={unitId}");

                Bitmap bitmap = ExtractBitmapFromBir(birData);
                string base64 = BitmapToBase64Png(bitmap);

                return new FingerprintScanResult
                {
                    Image = bitmap,
                    ImageBase64 = base64,
                    Template = null,
                    Metadata = new FingerprintScanMetadata
                    {
                        DeviceName = "WinBio Unit " + unitId,
                        Quality = 80,
                        CapturedAt = DateTime.Now
                    }
                };
            }
            finally
            {
                NativeMethods.WinBioFree(samplePtr);
            }
        }

        private void CloseSession(uint sessionHandle)
        {
            lock (_lock)
            {
                if (_hasActiveSession && _sessionHandle == sessionHandle)
                {
                    NativeMethods.WinBioCloseSession(sessionHandle);
                    _hasActiveSession = false;
                    Debug.WriteLine($"[WinBio] Session {sessionHandle} closed");
                }
            }
        }

        #region BIR / ANSI-381 Image Extraction

        private static Bitmap ExtractBitmapFromBir(byte[] birData)
        {
            int[] candidateHeaderSizes = { 40, 32, 36, 44, 48 };

            foreach (int headerSize in candidateHeaderSizes)
            {
                if (headerSize + 8 > birData.Length) continue;

                uint stdSize = BitConverter.ToUInt32(birData, headerSize);
                uint stdOffset = BitConverter.ToUInt32(birData, headerSize + 4);

                if (stdOffset == 0 || stdSize == 0) continue;
                if (stdOffset >= birData.Length || stdOffset + stdSize > birData.Length) continue;

                Debug.WriteLine(
                    $"[WinBio] Trying headerSize={headerSize}: " +
                    $"StdData offset={stdOffset}, size={stdSize}");

                byte[] stdData = new byte[stdSize];
                Array.Copy(birData, (int)stdOffset, stdData, 0, (int)stdSize);

                Bitmap bmp = TryParseAnsi381(stdData);
                if (bmp != null) return bmp;

                bmp = TryParseRawGrayscale(stdData);
                if (bmp != null) return bmp;
            }

            Bitmap fallback = TryParseAnsi381(birData);
            if (fallback != null) return fallback;

            fallback = TryParseRawGrayscale(birData);
            if (fallback != null) return fallback;

            throw new InvalidOperationException(
                "Could not extract a fingerprint image from the captured data.");
        }

        private static Bitmap TryParseAnsi381(byte[] data)
        {
            const int HEADER_SIZE = 36;
            if (data.Length < HEADER_SIZE + 8) return null;

            bool isFir = data[0] == 0x46 && data[1] == 0x49
                      && data[2] == 0x52 && data[3] == 0x00;
            if (!isFir) return null;

            Debug.WriteLine("[WinBio] ANSI-381 (FIR) header detected");

            byte pixelDepth = data[32];
            if (pixelDepth == 0) pixelDepth = 8;

            int width = (data[40] << 8) | data[41];
            int height = (data[42] << 8) | data[43];

            if (width <= 0 || width > 2000 || height <= 0 || height > 2000)
            {
                Debug.WriteLine($"[WinBio] ANSI-381 bad dimensions {width}x{height}");
                return null;
            }

            int bytesPerPixel = Math.Max(1, pixelDepth / 8);
            int pixelCount = width * height * bytesPerPixel;

            foreach (int viewHeaderLen in new[] { 9, 8, 10, 14 })
            {
                int pixelStart = HEADER_SIZE + viewHeaderLen;
                if (pixelStart + pixelCount <= data.Length)
                {
                    Debug.WriteLine(
                        $"[WinBio] Extracting {width}x{height}@{pixelDepth}bpp, " +
                        $"viewHeader={viewHeaderLen}, pixelStart={pixelStart}");
                    return CreateGrayscaleBitmap(data, pixelStart, width, height);
                }
            }

            Debug.WriteLine("[WinBio] ANSI-381 pixel data size mismatch");
            return null;
        }

        private static readonly int[][] KnownSensorResolutions =
        {
            new[] { 354, 390 },  // U.are.U 4500
            new[] { 355, 390 },
            new[] { 356, 392 },
            new[] { 352, 384 },
            new[] { 320, 480 },
            new[] { 256, 360 },
            new[] { 288, 384 },
            new[] { 300, 400 },
            new[] { 260, 300 },
            new[] { 400, 500 }
        };

        private static Bitmap TryParseRawGrayscale(byte[] data)
        {
            foreach (var res in KnownSensorResolutions)
            {
                if (data.Length == res[0] * res[1])
                {
                    Debug.WriteLine($"[WinBio] Raw grayscale match: {res[0]}x{res[1]}");
                    return CreateGrayscaleBitmap(data, 0, res[0], res[1]);
                }
            }

            int total = data.Length;
            for (int w = 200; w <= 600; w++)
            {
                if (total % w != 0) continue;
                int h = total / w;
                if (h >= 200 && h <= 800)
                {
                    Debug.WriteLine($"[WinBio] Guessed raw {w}x{h}");
                    return CreateGrayscaleBitmap(data, 0, w, h);
                }
            }

            return null;
        }

        private static Bitmap CreateGrayscaleBitmap(byte[] data, int offset, int width, int height)
        {
            var bmp = new Bitmap(width, height, PixelFormat.Format8bppIndexed);

            ColorPalette palette = bmp.Palette;
            for (int i = 0; i < 256; i++)
                palette.Entries[i] = Color.FromArgb(i, i, i);
            bmp.Palette = palette;

            BitmapData bmpData = bmp.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format8bppIndexed);
            try
            {
                for (int y = 0; y < height; y++)
                {
                    IntPtr destRow = IntPtr.Add(bmpData.Scan0, y * bmpData.Stride);
                    int srcOffset = offset + y * width;
                    if (srcOffset + width > data.Length) break;
                    Marshal.Copy(data, srcOffset, destRow, width);
                }
            }
            finally
            {
                bmp.UnlockBits(bmpData);
            }

            return bmp;
        }

        #endregion

        private static string BitmapToBase64Png(Bitmap bmp)
        {
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
            }
        }

        private static string GetRejectDetailMessage(uint detail)
        {
            switch (detail)
            {
                case 1: return "Finger too high";
                case 2: return "Finger too low";
                case 3: return "Finger too far left";
                case 4: return "Finger too far right";
                case 5: return "Finger moved too fast";
                case 6: return "Finger moved too slow";
                case 7: return "Poor image quality";
                case 8: return "Finger too skewed";
                case 9: return "Finger swipe too short";
                case 10: return "Image merge failure";
                default: return $"Unknown (0x{detail:X})";
            }
        }

        private static class NativeMethods
        {
            public const uint WINBIO_TYPE_FINGERPRINT = 0x00000008;
            public const uint WINBIO_POOL_SYSTEM = 1;
            public const uint WINBIO_FLAG_DEFAULT = 0x00000000;
            public const byte WINBIO_NO_PURPOSE_AVAILABLE = 0x00;
            public const byte WINBIO_PURPOSE_VERIFY = 0x01;
            public const byte WINBIO_PURPOSE_ENROLL_FOR_VERIFICATION = 0x10;
            public const byte WINBIO_DATA_FLAG_RAW = 0x01;
            public const byte WINBIO_DATA_FLAG_INTERMEDIATE = 0x02;

            public const int S_OK = 0;
            public const int E_INVALIDARG = unchecked((int)0x80070057);
            public const int WINBIO_E_CANCELED = unchecked((int)0x80098003);
            public const int WINBIO_E_BAD_CAPTURE = unchecked((int)0x80098004);

            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
            public struct WINBIO_UNIT_SCHEMA
            {
                public uint UnitId;
                public uint PoolType;
                public uint BiometricFactor;
                public uint SensorSubType;
                public uint Capabilities;
                [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
                public string DeviceInstanceId;
                [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
                public string Description;
                [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
                public string Manufacturer;
                [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
                public string Model;
                [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
                public string SerialNumber;
                public uint FirmwareVersionMajor;
                public uint FirmwareVersionMinor;
            }

            [DllImport("winbio.dll")]
            public static extern int WinBioEnumBiometricUnits(
                uint Factor,
                out IntPtr UnitSchemaArray,
                out IntPtr UnitCount);

            [DllImport("winbio.dll")]
            public static extern int WinBioOpenSession(
                uint Factor,
                uint PoolType,
                uint Flags,
                IntPtr UnitArray,
                IntPtr UnitCount,
                IntPtr DatabaseId,
                out uint SessionHandle);

            [DllImport("winbio.dll")]
            public static extern int WinBioCaptureSample(
                uint SessionHandle,
                byte Purpose,
                byte Flags,
                out uint UnitId,
                out IntPtr Sample,
                out IntPtr SampleSize,
                out uint RejectDetail);

            [DllImport("winbio.dll")]
            public static extern int WinBioCloseSession(uint SessionHandle);

            [DllImport("winbio.dll")]
            public static extern int WinBioFree(IntPtr Address);

            [DllImport("winbio.dll")]
            public static extern int WinBioCancel(uint SessionHandle);
        }
    }
}
