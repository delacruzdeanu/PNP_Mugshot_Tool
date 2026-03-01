using System;
using System.Collections.Generic;
using System.Drawing;

namespace PNP_Mugshot.Services
{
    public class CameraDeviceInfo
    {
        public string Name { get; set; }
        public string MonikerString { get; set; }
    }

    public delegate void FrameReceivedHandler(object sender, Bitmap frame);

    public interface ICameraService : IDisposable
    {
        event FrameReceivedHandler FrameReceived;

        IList<CameraDeviceInfo> GetAvailableDevices();

        void Start(string monikerString);

        void Stop();

        bool IsRunning { get; }
    }
}
