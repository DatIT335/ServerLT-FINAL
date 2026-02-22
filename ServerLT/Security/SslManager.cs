using System;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.IO;

namespace ServerLT.Security
{
    public class SslManager
    {
        private X509Certificate2 _serverCertificate;

        public SslManager(string certPath, string password)
        {
            // Lấy chứng chỉ từ file
            _serverCertificate = CertGenerator.GetCertificate(certPath, password);
        }

        // Biến một NetworkStream bình thường thành SslStream bảo mật
        public SslStream CreateSslStream(Stream networkStream)
        {
            SslStream sslStream = new SslStream(networkStream, false);
            try
            {
                // Bắt đầu quá trình bắt tay (Handshake) SSL
                sslStream.AuthenticateAsServer(
                    _serverCertificate,
                    clientCertificateRequired: false, // Yêu cầu CA xác thực Client nếu cần
                    enabledSslProtocols: SslProtocols.Tls12 | SslProtocols.Tls13,
                    checkCertificateRevocation: false);

                return sslStream;
            }
            catch (Exception ex)
            {
                sslStream.Dispose();
                throw new Exception("Lỗi thiết lập SSL: " + ex.Message);
            }
        }
    }
}