using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using AForge.Video;
using AForge.Video.DirectShow;

namespace PNP_Mugshot.Services
{
    public class CameraService : ICameraService
    {
        private VideoCaptureDevice _device;
        private bool _disposed;

        public event FrameReceivedHandler FrameReceived;

        public bool IsRunning
        {
            get { return _device != null && _device.IsRunning; }
        }

        public IList<CameraDeviceInfo> GetAvailableDevices()
        {
            var result = new List<CameraDeviceInfo>();
            var collection = new FilterInfoCollection(FilterCategory.VideoInputDevice);

            foreach (FilterInfo info in collection)
            {
                result.Add(new CameraDeviceInfo
                {
                    Name = info.Name,
                    MonikerString = info.MonikerString
                });
            }

            return result;
        }

        public void Start(string monikerString)
        {
            Stop();

            _device = new VideoCaptureDevice(monikerString);
            _device.NewFrame += OnNewFrame;
            _device.Start();
        }

        private const int StopTimeoutMs = 2000;

        public void Stop()
        {
            if (_device == null)
                return;

            _device.NewFrame -= OnNewFrame;

            if (_device.IsRunning)
            {
                _device.SignalToStop();

                var waitThread = new Thread(() =>
                {
                    try { _device?.WaitForStop(); }
                    catch { /* device already gone */ }
                });
                waitThread.IsBackground = true;
                waitThread.Start();

                if (!waitThread.Join(StopTimeoutMs))
                {
                    // Timed out; let the background thread die with the process
                }
            }

            _device = null;
        }

        private void OnNewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            try
            {
                var frame = (Bitmap)eventArgs.Frame.Clone();
                FrameReceived?.Invoke(this, frame);
            }
            catch
            {
                // Frame delivery failed; caller will handle reconnection
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            Stop();
            _disposed = true;
        }
    }
}
