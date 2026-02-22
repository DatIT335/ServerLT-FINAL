using System;
using NAudio.Wave;

namespace ServerLT.Media
{
    public class AudioCapturer
    {
        private WaveInEvent _waveIn;

        public event Action<byte[]> OnAudioCaptured;

        public void Start()
        {
            _waveIn = new WaveInEvent();
            _waveIn.WaveFormat = new WaveFormat(8000, 16, 1); // 8kHz, 16bit, Mono (đủ cho đàm thoại)
            _waveIn.DataAvailable += (s, e) =>
            {
                byte[] audioData = new byte[e.BytesRecorded];
                Array.Copy(e.Buffer, audioData, e.BytesRecorded);
                OnAudioCaptured?.Invoke(audioData);
            };
            _waveIn.StartRecording();
        }

        public void Stop()
        {
            _waveIn?.StopRecording();
            _waveIn?.Dispose();
        }
    }
}