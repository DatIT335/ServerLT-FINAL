using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace ServerLT.Security
{
    public static class CertGenerator
    {
        public static X509Certificate2 GetCertificate(string fileName, string password)
        {
            // Nếu chưa có file thì tạo mới
            if (!File.Exists(fileName))
            {
                using (RSA rsa = RSA.Create(2048))
                {
                    var request = new CertificateRequest(
                        "CN=ServerLT_LAN_Service",
                        rsa,
                        HashAlgorithmName.SHA256,
                        RSASignaturePadding.Pkcs1);

                    request.CertificateExtensions.Add(
                        new X509EnhancedKeyUsageExtension(
                            new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false));

                    var certificate = request.CreateSelfSigned(
                        DateTimeOffset.Now.AddDays(-1),
                        DateTimeOffset.Now.AddYears(10));

                    // Xuất ra file PFX
                    File.WriteAllBytes(fileName, certificate.Export(X509ContentType.Pfx, password));
                }
            }
            // Trả về chứng chỉ để Server sử dụng
            return new X509Certificate2(fileName, password);
        }
    }
}