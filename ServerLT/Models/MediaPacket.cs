using System;

namespace ServerLT.Models
{
    [Serializable]
    public class MediaPacket
    {
        public string Type { get; set; } // "VIDEO" hoặc "AUDIO"
        public byte[] Data { get; set; } // Dữ liệu đã mã hóa AES
        public byte[] IV { get; set; }   // Vector khởi tạo cho AES
    }
}