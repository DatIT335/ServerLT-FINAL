using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Net.Security;
using System.Threading.Tasks;
using System.Text.Json;
using System.IO;
using ServerLT.Security;
using ServerLT.Models;
using ServerLT.Database;

namespace ServerLT.Network
{
    public class TcpServer
    {
        private TcpListener _listener;
        private readonly List<SslStream> _clients = new List<SslStream>();
        private readonly SslManager _sslManager;
        private bool _isRunning;

        // Sự kiện thông báo Log và Người dùng mới kết nối cho UI (Form1)
        public event Action<string, string> OnLog;
        public event Action<string, string> OnUserJoin;

        public TcpServer(string certPath, string certPass)
        {
            _sslManager = new SslManager(certPath, certPass);
        }

        public void Start(int port)
        {
            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
            _isRunning = true;
            OnLog?.Invoke("Hệ thống", $"Server bắt đầu lắng nghe tại cổng {port} qua SSL...");

            Task.Run(AcceptClientsAsync);
        }

        private async Task AcceptClientsAsync()
        {
            while (_isRunning)
            {
                try
                {
                    TcpClient tcpClient = await _listener.AcceptTcpClientAsync();
                    // Mỗi Client sẽ được xử lý trên một luồng riêng biệt để không gây treo Server
                    _ = Task.Run(() => HandleClientAsync(tcpClient));
                }
                catch (Exception ex)
                {
                    OnLog?.Invoke("Lỗi Hệ thống", "Lỗi chấp nhận kết nối: " + ex.Message);
                }
            }
        }

        private async Task HandleClientAsync(TcpClient tcpClient)
        {
            string ip = tcpClient.Client.RemoteEndPoint.ToString();
            SslStream sslStream = null;

            try
            {
                // 1. Thiết lập đường truyền bảo mật SSL/TLS
                sslStream = _sslManager.CreateSslStream(tcpClient.GetStream());

                // 2. Nhận dữ liệu đăng nhập bằng giao thức Length-Prefix
                byte[] loginBytes = await ReadMessageAsync(sslStream);
                var loginData = JsonSerializer.Deserialize<LoginDTO>(loginBytes);

                // 3. Xác thực tài khoản với SQLite
                if (DatabaseManager.VerifyUser(loginData.Username, loginData.Password))
                {
                    OnLog?.Invoke(ip, $"User '{loginData.Username}' đăng nhập thành công.");

                    // Kích hoạt sự kiện để Form1 cập nhật bảng DataGridView
                    OnUserJoin?.Invoke(loginData.Username, ip);

                    lock (_clients) { _clients.Add(sslStream); }

                    // Vòng lặp giữ kết nối bất đồng bộ
                    byte[] buffer = new byte[1024];
                    while (tcpClient.Connected)
                    {
                        // Đọc để phát hiện nếu Client ngắt kết nối đột ngột
                        int read = await sslStream.ReadAsync(buffer, 0, buffer.Length);
                        if (read == 0) break;
                    }
                }
                else
                {
                    OnLog?.Invoke(ip, $"Từ chối đăng nhập: Sai tài khoản hoặc mật khẩu.");
                    tcpClient.Close();
                }
            }
            catch (Exception ex)
            {
                OnLog?.Invoke(ip, "Ngắt kết nối: " + ex.Message);
            }
            finally
            {
                if (sslStream != null) lock (_clients) { _clients.Remove(sslStream); }
                tcpClient.Dispose();
            }
        }

        // Phát dữ liệu (Video/Audio) tới tất cả các Client đang online
        public void BroadcastMedia(MediaPacket packet)
        {
            // Chuyển gói tin sang dạng JSON byte array
            byte[] jsonBytes = JsonSerializer.SerializeToUtf8Bytes(packet);

            // Giao thức Length-Prefix: Gửi 4 byte độ dài trước để Client biết dung lượng cần nhận
            byte[] lengthHeader = BitConverter.GetBytes(jsonBytes.Length);

            lock (_clients)
            {
                for (int i = _clients.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        var stream = _clients[i];
                        stream.Write(lengthHeader); // Gửi header độ dài
                        stream.Write(jsonBytes);    // Gửi nội dung gói tin
                        stream.Flush();
                    }
                    catch
                    {
                        // Nếu gửi lỗi, coi như Client đã mất kết nối và loại bỏ khỏi danh sách
                        _clients[i].Dispose();
                        _clients.RemoveAt(i);
                    }
                }
            }
        }

        // Hàm phụ trợ đọc dữ liệu TCP theo đúng độ dài được quy định bởi Header
        private async Task<byte[]> ReadMessageAsync(SslStream stream)
        {
            // Đọc 4 byte header để biết độ dài thực tế
            byte[] sizeBuffer = new byte[4];
            int readSize = await stream.ReadAsync(sizeBuffer, 0, 4);
            if (readSize < 4) throw new Exception("Header không hợp lệ.");

            int size = BitConverter.ToInt32(sizeBuffer, 0);

            // Đọc đủ số lượng byte của gói tin dựa trên độ dài đã lấy
            byte[] messageBuffer = new byte[size];
            int totalRead = 0;
            while (totalRead < size)
            {
                int read = await stream.ReadAsync(messageBuffer, totalRead, size - totalRead);
                if (read == 0) break;
                totalRead += read;
            }
            return messageBuffer;
        }
    }
}