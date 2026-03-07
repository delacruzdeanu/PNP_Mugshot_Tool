using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using PNP_Mugshot.Models;

namespace PNP_Mugshot.Services
{
    public class FingerprintDeviceInfo
    {
        public string DeviceId { get; set; }
        public string Name { get; set; }
    }

    public class FingerprintScanResult
    {
        public Bitmap Image { get; set; }
        public string ImageBase64 { get; set; }
        public string Template { get; set; }
        public FingerprintScanMetadata Metadata { get; set; }
    }

    public interface IFingerprintService : IDisposable
    {
        Task<FingerprintScanResult> StartScanAsync(string deviceId);
        void CancelScan();
        List<FingerprintDeviceInfo> ListDevices();
        bool IsScanning { get; }
    }
}
