using System;
using Microsoft.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;

using Microsoft.Data.SqlClient;

namespace ChatCommon
{
    public static class DatabaseHelper
    {
        private static readonly string connectionString = "Server=[ZÉO\\Tai Tai];Database=ChatUsers;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;";


        public static void InitializeDatabase()
        {
            using (var conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    var cmd = new SqlCommand(@"
                        IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
                        BEGIN
                            CREATE TABLE Users (
                                Username VARCHAR(50) PRIMARY KEY,
                                Password VARCHAR(64) NOT NULL,
                                Role VARCHAR(20) NOT NULL
                            );
                        END", conn);
                    cmd.ExecuteNonQuery();

                    cmd = new SqlCommand(@"
                        IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ChatHistory')
                        BEGIN
                            CREATE TABLE ChatHistory (
                                Id INT IDENTITY(1,1) PRIMARY KEY,
                                Username VARCHAR(50),
                                Message VARCHAR(1000),
                                Timestamp DATETIME DEFAULT GETDATE()
                            );
                        END", conn);
                    cmd.ExecuteNonQuery();

                    cmd = new SqlCommand(@"
                        IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'FileHistory')
                        BEGIN
                            CREATE TABLE FileHistory (
                                Id INT IDENTITY(1,1) PRIMARY KEY,
                                Username VARCHAR(50),
                                FileName VARCHAR(255),
                                FilePath VARCHAR(500),
                                FileSize INT,
                                Timestamp DATETIME DEFAULT GETDATE()
                            );
                        END", conn);
                    cmd.ExecuteNonQuery();
                }
                catch (SqlException ex)
                {
                    throw new Exception("Lỗi SQL khi khởi tạo database: " + ex.Message);
                }
                catch (Exception ex)
                {
                    throw new Exception("Lỗi khởi tạo database: " + ex.Message);
                }
            }
        }

        public static (bool isValid, string role) ValidateUser(string username, string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                return (false, null);

            using (var conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string query = "SELECT Password, Role FROM Users WHERE Username = @Username";
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", (object)username ?? DBNull.Value);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string storedHash = reader["Password"]?.ToString();
                                string role = reader["Role"]?.ToString();
                                if (string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(role))
                                    return (false, null);

                                Console.WriteLine($"Debug: Stored hash from DB for {username}: {storedHash}");
                                Console.WriteLine($"Debug: Input hash for {username}: {password}");
                                return (storedHash == password, role);
                            }
                            return (false, null); // Username không tồn tại
                        }
                    }
                }
                catch (SqlException ex)
                {
                    throw new Exception("Lỗi SQL khi xác thực user: " + ex.Message);
                }
                catch (Exception ex)
                {
                    throw new Exception("Lỗi xác thực user: " + ex.Message);
                }
            }
        }

        public static void SaveChatMessage(string username, string message)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(message))
                throw new ArgumentException("Username hoặc Message không được để trống.");

            using (var conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string query = "INSERT INTO ChatHistory (Username, Message) VALUES (@Username, @Message)";
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", username);
                        cmd.Parameters.AddWithValue("@Message", message);
                        cmd.ExecuteNonQuery();
                    }
                }
                catch (SqlException ex)
                {
                    throw new Exception("Lỗi SQL khi lưu lịch sử chat: " + ex.Message);
                }
                catch (Exception ex)
                {
                    throw new Exception("Lỗi lưu lịch sử chat: " + ex.Message);
                }
            }
        }

        public static void SaveFileHistory(string username, string fileName, string filePath, long fileSize)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(filePath) || fileSize < 0)
                throw new ArgumentException("Thông tin file không hợp lệ.");

            using (var conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    Console.WriteLine($"Debug: Saving file history - Username: {username}, FileName: {fileName}, FilePath: {filePath}, FileSize: {fileSize}");
                    string query = "INSERT INTO FileHistory (Username, FileName, FilePath, FileSize) VALUES (@Username, @FileName, @FilePath, @FileSize)";
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", username);
                        cmd.Parameters.AddWithValue("@FileName", fileName);
                        cmd.Parameters.AddWithValue("@FilePath", filePath);
                        cmd.Parameters.AddWithValue("@FileSize", fileSize);
                        cmd.ExecuteNonQuery();
                    }
                }
                catch (SqlException ex)
                {
                    Console.WriteLine($"SQL Error in SaveFileHistory: {ex.Message}");
                    throw new Exception("Lỗi SQL khi lưu lịch sử file: " + ex.Message);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"General Error in SaveFileHistory: {ex.Message}");
                    throw new Exception("Lỗi lưu lịch sử file: " + ex.Message);
                }
            }
        }
    }
}