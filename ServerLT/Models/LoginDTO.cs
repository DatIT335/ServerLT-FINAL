using System;

namespace ServerLT.Models
{
    [Serializable] // Bắt buộc phải có để truyền qua mạng
    public class LoginDTO
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }
}