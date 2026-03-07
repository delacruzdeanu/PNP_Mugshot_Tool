using System;
using System.Drawing;

namespace PNP_Mugshot.Models
{
    public enum FingerprintState
    {
        Idle,
        Ready,
        Scanning,
        Success,
        Saved,
        Error
    }

    public class FingerprintScanMetadata
    {
        public string DeviceName { get; set; }
        public int Quality { get; set; }
        public DateTime CapturedAt { get; set; }
    }

    public class FingerprintData : IDisposable
    {
        public Bitmap Image { get; set; }
        public string ImageBase64 { get; set; }
        public string Template { get; set; }
        public FingerprintScanMetadata Metadata { get; set; }
        public FingerprintState State { get; set; } = FingerprintState.Idle;

        public void Dispose()
        {
            Image?.Dispose();
            Image = null;
        }
    }
}
