using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using ServerLT.Network;
using ServerLT.Security;
using ServerLT.Database;
using ServerLT.Media;
using ServerLT.Models;

namespace ServerLT
{
    public partial class Form1 : Form
    {
        // --- CÁC THÀNH PHẦN GIAO DIỆN ---
        private Button btnStart, btnStop, btnAddUser;
        private TextBox txtLog, txtNewUser, txtNewPass;
        private PictureBox picPreview;
        private Label lblStatus, lblTitle, lblAddUserTitle;
        private DataGridView dgvUsers;

        // --- CÁC ĐỐI TƯỢNG LOGIC ---
        private TcpServer _tcpServer;
        private VideoCapturer _videoCapturer;
        private AudioCapturer _audioCapturer;
        private byte[] _sessionKey = EncriptionService.GetStaticKey();

        public Form1()
        {
            SetupInterface();
            this.Load += Form1_Load;

            // Đảm bảo giải phóng thiết bị khi đóng ứng dụng
            this.FormClosing += (s, e) => {
                _videoCapturer?.Stop();
                _audioCapturer?.Stop();
                _tcpServer?.Stop();
            };
        }

        #region --- THIẾT KẾ GIAO DIỆN ---
        private void SetupInterface()
        {
            this.Text = "ServerLT Pro - Video & Audio Broadcasting";
            this.Size = new Size(1000, 750);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(30, 30, 30);

            lblTitle = new Label
            {
                Text = "BẢNG ĐIỀU KHIỂN HỆ THỐNG SERVER",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(20, 15),
                AutoSize = true
            };

            picPreview = new PictureBox
            {
                Size = new Size(400, 300),
                Location = new Point(20, 55),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Black
            };

            txtLog = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Size = new Size(540, 200),
                Location = new Point(430, 55),
                BackColor = Color.Black,
                ForeColor = Color.Lime,
                Font = new Font("Consolas", 9)
            };

            dgvUsers = new DataGridView
            {
                Size = new Size(540, 220),
                Location = new Point(430, 265),
                BackgroundColor = Color.FromArgb(45, 45, 45),
                ForeColor = Color.Black,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                AllowUserToAddRows = false,
                ReadOnly = true,
                RowHeadersVisible = false
            };
            dgvUsers.Columns.Add("Username", "Tên User");
            dgvUsers.Columns.Add("IP", "Địa chỉ IP");
            dgvUsers.Columns.Add("Time", "Giờ vào");

            lblAddUserTitle = new Label
            {
                Text = "QUẢN LÝ TÀI KHOẢN SQLITE",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.LightGray,
                Location = new Point(20, 480),
                AutoSize = true
            };

            txtNewUser = new TextBox { PlaceholderText = "Tên đăng nhập", Location = new Point(20, 510), Width = 150, Font = new Font("Segoe UI", 10) };
            txtNewPass = new TextBox { PlaceholderText = "Mật khẩu", Location = new Point(180, 510), Width = 150, Font = new Font("Segoe UI", 10) };

            btnAddUser = new Button
            {
                Text = "THÊM USER",
                Size = new Size(100, 30),
                Location = new Point(340, 507),
                BackColor = Color.Teal,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnAddUser.Click += btnAddUser_Click;

            btnStart = new Button
            {
                Text = "START SERVER",
                Size = new Size(150, 45),
                Location = new Point(20, 370),
                BackColor = Color.DarkGreen,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnStart.Click += btnStart_Click;

            btnStop = new Button
            {
                Text = "STOP SERVER",
                Size = new Size(150, 45),
                Location = new Point(180, 370),
                BackColor = Color.DarkRed,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Enabled = false,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnStop.Click += btnStop_Click;

            lblStatus = new Label
            {
                Text = "Trạng thái: Sẵn sàng",
                ForeColor = Color.Yellow,
                Location = new Point(20, 430),
                AutoSize = true,
                Font = new Font("Segoe UI", 11, FontStyle.Italic)
            };

            this.Controls.AddRange(new Control[] {
                lblTitle, picPreview, txtLog, dgvUsers,
                btnStart, btnStop, lblStatus,
                lblAddUserTitle, txtNewUser, txtNewPass, btnAddUser
            });
        }
        #endregion

        #region --- LOGIC XỬ LÝ ---
        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                // Khởi tạo DB SQLite và Chứng chỉ SSL
                DatabaseManager.InitDatabase();
                CertGenerator.GetCertificate("server.pfx", "123456");

                _tcpServer = new TcpServer("server.pfx", "123456");
                _videoCapturer = new VideoCapturer();
                _audioCapturer = new AudioCapturer();

                // Sự kiện hệ thống
                _tcpServer.OnLog += (senderName, message) => AppendLog($"{senderName}: {message}");

                _tcpServer.OnUserJoin += (username, ip) => {
                    this.Invoke((MethodInvoker)delegate {
                        dgvUsers.Rows.Add(username, ip, DateTime.Now.ToString("HH:mm:ss"));
                        AppendLog($"Hệ thống: {username} ({ip}) đã đăng nhập.");
                    });
                };

                // XỬ LÝ VIDEO
                _videoCapturer.OnFrameCaptured += (frameData) => {
                    this.Invoke((MethodInvoker)delegate {
                        using (var ms = new MemoryStream(frameData))
                            picPreview.Image = Image.FromStream(ms);
                    });

                    byte[] iv;
                    byte[] encrypted = EncriptionService.EncryptAES(frameData, _sessionKey, out iv);
                    _tcpServer.BroadcastMedia(new MediaPacket { Type = "VIDEO", Data = encrypted, IV = iv });
                };

                // FIX LỖI: Bổ sung xử lý ÂM THANH để Client có thể nghe thấy
                _audioCapturer.OnAudioCaptured += (audioData) => {
                    byte[] iv;
                    // Mã hóa âm thanh tương tự video để bảo mật
                    byte[] encrypted = EncriptionService.EncryptAES(audioData, _sessionKey, out iv);

                    // Phát sóng gói tin Audio tới tất cả Client đang kết nối
                    _tcpServer.BroadcastMedia(new MediaPacket { Type = "AUDIO", Data = encrypted, IV = iv });
                };

                AppendLog("Hệ thống: Khởi tạo hoàn tất.");
            }
            catch (Exception ex) { MessageBox.Show("Lỗi khởi tạo: " + ex.Message); }
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            try
            {
                _tcpServer.Start(8888);
                _videoCapturer.Start();
                _audioCapturer.Start(); // Bắt đầu thu âm từ Microphone

                btnStart.Enabled = false;
                btnStop.Enabled = true;
                lblStatus.Text = "Trạng thái: Đang phát (Port 8888)";
                lblStatus.ForeColor = Color.Lime;
                AppendLog("Server: Bắt đầu truyền phát nội dung.");
            }
            catch (Exception ex) { MessageBox.Show("Lỗi: " + ex.Message); }
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            _videoCapturer.Stop();
            _audioCapturer.Stop();
            _tcpServer.Stop();

            btnStart.Enabled = true;
            btnStop.Enabled = false;
            lblStatus.Text = "Trạng thái: Đã dừng";
            lblStatus.ForeColor = Color.Red;
            AppendLog("Server: Đã ngừng phát.");
        }

        private void btnAddUser_Click(object sender, EventArgs e)
        {
            string user = txtNewUser.Text.Trim();
            string pass = txtNewPass.Text.Trim();

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ thông tin!");
                return;
            }

            // Lưu vào SQLite
            if (DatabaseManager.AddUser(user, pass))
            {
                AppendLog($"Hệ thống: Đã thêm tài khoản '{user}'.");
                txtNewUser.Clear(); txtNewPass.Clear();
            }
            else
            {
                MessageBox.Show("Tài khoản đã tồn tại hoặc lỗi DB!");
            }
        }

        private void AppendLog(string message)
        {
            if (txtLog.InvokeRequired)
            {
                txtLog.Invoke(new Action(() => AppendLog(message)));
                return;
            }
            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        }
        #endregion
    }
}