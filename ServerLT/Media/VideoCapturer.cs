using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using AForge.Video;
using AForge.Video.DirectShow;

namespace ServerLT.Media
{
    public class VideoCapturer
    {
        private FilterInfoCollection _videoDevices;
        private VideoCaptureDevice _videoSource;

        // Sự kiện trả về mảng byte của ảnh JPEG
        public event Action<byte[]> OnFrameCaptured;

        public void Start()
        {
            _videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
            if (_videoDevices.Count == 0) return;

            _videoSource = new VideoCaptureDevice(_videoDevices[0].MonikerString);
            _videoSource.NewFrame += (s, e) =>
            {
                using (Bitmap bitmap = (Bitmap)e.Frame.Clone())
                {
                    using (MemoryStream ms = new MemoryStream())
                    {
                        // Nén ảnh xuống định dạng JPEG chất lượng thấp để mượt LAN
                        bitmap.Save(ms, ImageFormat.Jpeg);
                        OnFrameCaptured?.Invoke(ms.ToArray());
                    }
                }
            };
            _videoSource.Start();
        }

        public void Stop()
        {
            if (_videoSource != null && _videoSource.IsRunning)
                _videoSource.SignalToStop();
        }
    }
}