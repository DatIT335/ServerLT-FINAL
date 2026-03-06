using System;
using System.Data;
using System.Data.SQLite;
using System.IO;

namespace ServerLT.Database
{
    public static class DatabaseManager
    {
        // Tên file database sẽ nằm cùng thư mục với file chạy .exe
        private static string dbPath = "server_data.db";
        private static string connectionString = $"Data Source={dbPath};Version=3;";

        public static void InitDatabase()
        {
            // Nếu chưa có file db thì tạo mới
            if (!File.Exists(dbPath))
            {
                SQLiteConnection.CreateFile(dbPath);
            }

            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();

                // 1. Tạo bảng Users để lưu tài khoản
                string createUsersTable = @"
                    CREATE TABLE IF NOT EXISTS Users (
                        Username TEXT PRIMARY KEY, 
                        Password TEXT NOT NULL
                    );";

                // 2. Tạo bảng Logs để lưu lịch sử truy cập
                string createLogsTable = @"
                    CREATE TABLE IF NOT EXISTS Logs (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        ClientInfo TEXT,
                        Action TEXT,
                        Timestamp DATETIME DEFAULT (datetime('now', 'localtime'))
                    );";

                using (var cmd = new SQLiteCommand(conn))
                {
                    cmd.CommandText = createUsersTable;
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = createLogsTable;
                    cmd.ExecuteNonQuery();

                    // Thêm sẵn một tài khoản admin để test nếu bảng trống
                    cmd.CommandText = "INSERT OR IGNORE INTO Users (Username, Password) VALUES ('admin', '123456');";
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // --- HÀM MỚI: Thêm tài khoản vào hệ thống ---
        public static bool AddUser(string username, string password)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();

                // Kiểm tra xem Username đã tồn tại chưa để tránh lỗi trùng khóa chính (Primary Key)
                string checkSql = "SELECT COUNT(*) FROM Users WHERE Username = @user";
                using (var checkCmd = new SQLiteCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@user", username);
                    if ((long)checkCmd.ExecuteScalar() > 0) return false;
                }

                // Thực hiện chèn thêm tài khoản mới
                string insertSql = "INSERT INTO Users (Username, Password) VALUES (@user, @pass)";
                using (var cmd = new SQLiteCommand(insertSql, conn))
                {
                    cmd.Parameters.AddWithValue("@user", username);
                    cmd.Parameters.AddWithValue("@pass", password);
                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        // Hàm kiểm tra đăng nhập (Sử dụng cho LoginDTO)
        public static bool VerifyUser(string username, string password)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT COUNT(*) FROM Users WHERE Username = @user AND Password = @pass";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@user", username);
                    cmd.Parameters.AddWithValue("@pass", password);
                    long count = (long)cmd.ExecuteScalar();
                    return count > 0;
                }
            }
        }

        // Hàm lưu lịch sử hoạt động
        public static void SaveLog(string clientInfo, string action)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = "INSERT INTO Logs (ClientInfo, Action) VALUES (@info, @action)";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@info", clientInfo);
                    cmd.Parameters.AddWithValue("@action", action);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}