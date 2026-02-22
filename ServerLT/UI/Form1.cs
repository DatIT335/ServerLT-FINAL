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
            this.FormClosing += (s, e) => {
                _videoCapturer?.Stop();
                _audioCapturer?.Stop();
            };
        }

        private void SetupInterface()
        {
            // 1. Cấu hình Form chính
            this.Text = "ServerLT - LAN Video Streaming & User Management";
            this.Size = new Size(1000, 750); // Tăng chiều cao để đủ chỗ cho phần thêm User
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(30, 30, 30);

            // 2. Tiêu đề chính
            lblTitle = new Label
            {
                Text = "BẢNG ĐIỀU KHIỂN HỆ THỐNG SERVER",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(20, 15),
                AutoSize = true
            };

            /*// 3. Khung xem Camera Server
            picPreview = new PictureBox
            {
                Size = new Size(400, 300),
                Location = new Point(20, 55),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Black
            };*/

            // 4. Ô hiển thị Log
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

            // 5. Bảng danh sách User Online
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

            // 6. Khu vực Thêm Tài Khoản Mới
            lblAddUserTitle = new Label
            {
                Text = "THÊM TÀI KHOẢN MỚI",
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

            // 7. Nút Điều khiển Server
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

            // 8. Trạng thái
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

        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                DatabaseManager.InitDatabase();
                CertGenerator.GetCertificate("server.pfx", "123456");

                _tcpServer = new TcpServer("server.pfx", "123456");
                _videoCapturer = new VideoCapturer();
                _audioCapturer = new AudioCapturer();

                _tcpServer.OnLog += (senderName, message) => AppendLog($"{senderName}: {message}");
                _tcpServer.OnUserJoin += (username, ip) => {
                    this.Invoke((MethodInvoker)delegate {
                        dgvUsers.Rows.Add(username, ip, DateTime.Now.ToString("HH:mm:ss"));
                        AppendLog($"Hệ thống: {username} ({ip}) đã đăng nhập.");
                    });
                };

                _videoCapturer.OnFrameCaptured += (frameData) => {
                    this.Invoke((MethodInvoker)delegate {
                        using (var ms = new MemoryStream(frameData))
                            picPreview.Image = Image.FromStream(ms);
                    });

                    byte[] iv;
                    byte[] encrypted = EncriptionService.EncryptAES(frameData, _sessionKey, out iv);
                    _tcpServer.BroadcastMedia(new MediaPacket { Type = "VIDEO", Data = encrypted, IV = iv });
                };

                AppendLog("Hệ thống: Sẵn sàng.");
            }
            catch (Exception ex) { MessageBox.Show("Lỗi: " + ex.Message); }
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            try
            {
                _tcpServer.Start(8888);
                _videoCapturer.Start();
                _audioCapturer.Start();
                btnStart.Enabled = false; btnStop.Enabled = true;
                lblStatus.Text = "Trạng thái: Đang phát (Port 8888)";
                lblStatus.ForeColor = Color.Lime;
                AppendLog("Server: Bắt đầu truyền phát.");
            }
            catch (Exception ex) { MessageBox.Show("Lỗi: " + ex.Message); }
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            _videoCapturer.Stop(); _audioCapturer.Stop();
            btnStart.Enabled = true; btnStop.Enabled = false;
            lblStatus.Text = "Trạng thái: Đã dừng";
            lblStatus.ForeColor = Color.Red;
            AppendLog("Server: Ngừng phát.");
        }

        private void btnAddUser_Click(object sender, EventArgs e)
        {
            string user = txtNewUser.Text.Trim();
            string pass = txtNewPass.Text.Trim();

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                MessageBox.Show("Vui lòng nhập đủ User và Pass!");
                return;
            }

            if (DatabaseManager.AddUser(user, pass))
            {
                AppendLog($"Hệ thống: Đã thêm tài khoản '{user}' thành công.");
                txtNewUser.Clear(); txtNewPass.Clear();
            }
            else
            {
                MessageBox.Show("Tài khoản đã tồn tại!");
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
    }
}