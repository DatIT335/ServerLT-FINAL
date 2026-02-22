using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ServerLT.Security // Lưu ý: Đổi thành ClientLT.Security khi copy sang project Client
{
    public static class EncriptionService
    {
        // --- 1. QUẢN LÝ KHÓA (KEYS) ---

        // Tạo một khóa 32-byte cố định để test (Sửa lỗi CS0117)
        // Cả Server và Client phải dùng chung chuỗi này thì mới giải mã được
        public static byte[] GetStaticKey()
        {
            string seed = "12345678901234567890123456789012"; // Chuỗi 32 ký tự
            return Encoding.UTF8.GetBytes(seed);
        }

        // Tạo khóa ngẫu nhiên cho mỗi phiên làm việc (Dùng cho thực tế)
        public static byte[] GenerateRandomKey()
        {
            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.GenerateKey();
                return aes.Key;
            }
        }

        // --- 2. MÃ HÓA AES (Dùng cho Video/Audio Stream) ---

        public static byte[] EncryptAES(byte[] data, byte[] key, out byte[] iv)
        {
            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Key = key;
                aes.GenerateIV();
                iv = aes.IV; // Xuất IV để gửi kèm gói tin

                using (var encryptor = aes.CreateEncryptor())
                {
                    return encryptor.TransformFinalBlock(data, 0, data.Length);
                }
            }
        }

        public static byte[] DecryptAES(byte[] cipherText, byte[] key, byte[] iv)
        {
            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Key = key;
                aes.IV = iv;

                using (var decryptor = aes.CreateDecryptor())
                {
                    return decryptor.TransformFinalBlock(cipherText, 0, cipherText.Length);
                }
            }
        }

        // --- 3. MÃ HÓA RSA (Dùng cho Mật khẩu/Chứng thực) ---

        // Mã hóa bằng Public Key
        public static byte[] EncryptRSA(string plainText, string publicKeyXML)
        {
            using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider(2048))
            {
                rsa.FromXmlString(publicKeyXML);
                return rsa.Encrypt(Encoding.UTF8.GetBytes(plainText), false);
            }
        }

        // Giải mã bằng Private Key (Chỉ Server làm việc này)
        public static string DecryptRSA(byte[] encryptedData, string privateKeyXML)
        {
            using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider(2048))
            {
                rsa.FromXmlString(privateKeyXML);
                byte[] decryptedBytes = rsa.Decrypt(encryptedData, false);
                return Encoding.UTF8.GetString(decryptedBytes);
            }
        }
    }
}