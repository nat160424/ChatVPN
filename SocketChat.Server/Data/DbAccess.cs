using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using SocketChat.Common;
using SocketChat.Common.Utils;

namespace SocketChat.Server.Data
{
    /// <summary>
    /// Database access layer for SQL Server LocalDB
    /// </summary>
    public class DbAccess
    {
        private readonly string _connectionString;

        public DbAccess()
        {
            // Set DataDirectory for |DataDirectory| substitution
            string dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data");
            if (!Directory.Exists(dataDir))
            {
                Directory.CreateDirectory(dataDir);
            }
            AppDomain.CurrentDomain.SetData("DataDirectory", dataDir);

            _connectionString = Config.DBConnectionString;
            Logger.Info($"Database initialized: {dataDir}", "DbAccess");
        }

        /// <summary>
        /// Get database connection
        /// </summary>
        private SqlConnection GetConnection()
        {
            return new SqlConnection(_connectionString);
        }

        #region User Management

        /// <summary>
        /// Authenticate user by username and password
        /// </summary>
        public UserDto AuthenticateUser(string username, string passwordHash)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    string query = @"SELECT Id, Username, PasswordHash, Role, PublicKey, CreatedAt, LastLogin 
                                   FROM Users WHERE Username = @Username AND PasswordHash = @PasswordHash";
                    
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", username);
                        cmd.Parameters.AddWithValue("@PasswordHash", passwordHash);
                        
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new UserDto
                                {
                                    Id = reader.GetInt32(0),
                                    Username = reader.GetString(1),
                                    PasswordHash = reader.GetString(2),
                                    Role = reader.GetString(3),
                                    PublicKey = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    CreatedAt = reader.GetDateTime(5),
                                    LastLogin = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6)
                                };
                            }
                        }
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                Logger.Error($"Authentication failed for {username}", "DbAccess", ex);
                return null;
            }
        }

        /// <summary>
        /// Register new user
        /// </summary>
        public bool RegisterUser(string username, string passwordHash, string role = "User")
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    string query = @"INSERT INTO Users (Username, PasswordHash, Role, CreatedAt) 
                                   VALUES (@Username, @PasswordHash, @Role, @CreatedAt)";
                    
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", username);
                        cmd.Parameters.AddWithValue("@PasswordHash", passwordHash);
                        cmd.Parameters.AddWithValue("@Role", role);
                        cmd.Parameters.AddWithValue("@CreatedAt", DateTime.Now);
                        
                        int rows = cmd.ExecuteNonQuery();
                        Logger.Info($"User registered: {username}", "DbAccess");
                        return rows > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to register user {username}", "DbAccess", ex);
                return false;
            }
        }

        /// <summary>
        /// Update user's last login time
        /// </summary>
        public void UpdateLastLogin(string username)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    string query = "UPDATE Users SET LastLogin = @LastLogin WHERE Username = @Username";
                    
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@LastLogin", DateTime.Now);
                        cmd.Parameters.AddWithValue("@Username", username);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to update last login for {username}", "DbAccess", ex);
            }
        }

        /// <summary>
        /// Update user's public key
        /// </summary>
        public void UpdatePublicKey(string username, string publicKey)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    string query = "UPDATE Users SET PublicKey = @PublicKey WHERE Username = @Username";
                    
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@PublicKey", publicKey);
                        cmd.Parameters.AddWithValue("@Username", username);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to update public key for {username}", "DbAccess", ex);
            }
        }

        #endregion

        #region Message Management

        /// <summary>
        /// Get all messages for a user (sent or received)
        /// </summary>
        public List<MessageDto> GetUserMessages(string username, int limit = 100)
        {
            var messages = new List<MessageDto>();
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    string query = @"SELECT TOP (@Limit) Sender, Receiver, CipherText, AESKeyEncrypted, IV, Timestamp 
                                   FROM Messages 
                                   WHERE Sender = @Username OR Receiver = @Username
                                   ORDER BY Timestamp DESC";
                    
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", username);
                        cmd.Parameters.AddWithValue("@Limit", limit);
                        
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                messages.Add(new MessageDto
                                {
                                    Sender = reader.GetString(0),
                                    Receiver = reader.GetString(1),
                                    CipherText = reader.GetString(2),
                                    AESKeyEncrypted = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    IV = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                    Timestamp = reader.GetDateTime(5)
                                });
                            }
                        }
                    }
                }
                
                // Reverse to show oldest first
                messages.Reverse();
                Logger.Info($"Loaded {messages.Count} messages for {username}", "DbAccess");
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to load messages for {username}", "DbAccess", ex);
            }
            return messages;
        }

        /// <summary>
        /// Save message to database
        /// </summary>
        public bool SaveMessage(MessageDto message)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    string query = @"INSERT INTO Messages (Sender, Receiver, CipherText, AESKeyEncrypted, IV, Timestamp) 
                                   VALUES (@Sender, @Receiver, @CipherText, @AESKeyEncrypted, @IV, @Timestamp)";
                    
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Sender", message.Sender ?? "");
                        cmd.Parameters.AddWithValue("@Receiver", message.Receiver ?? "");
                        cmd.Parameters.AddWithValue("@CipherText", message.CipherText ?? "");
                        cmd.Parameters.AddWithValue("@AESKeyEncrypted", message.AESKeyEncrypted ?? "");
                        cmd.Parameters.AddWithValue("@IV", message.IV ?? "");
                        cmd.Parameters.AddWithValue("@Timestamp", message.Timestamp);
                        
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Failed to save message", "DbAccess", ex);
                return false;
            }
        }

        #endregion

        #region File Management

        /// <summary>
        /// Save file metadata to database
        /// </summary>
        public bool SaveFileMetadata(FileDto file)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    string query = @"INSERT INTO Files (FileName, FilePath, FileSize, Sender, Receiver, AESKeyEncrypted, UploadTime) 
                                   VALUES (@FileName, @FilePath, @FileSize, @Sender, @Receiver, @AESKeyEncrypted, @UploadTime)";
                    
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@FileName", file.FileName ?? "");
                        cmd.Parameters.AddWithValue("@FilePath", file.FilePath ?? "");
                        cmd.Parameters.AddWithValue("@FileSize", file.FileSize);
                        cmd.Parameters.AddWithValue("@Sender", file.Sender ?? "");
                        cmd.Parameters.AddWithValue("@Receiver", file.Receiver ?? "");
                        cmd.Parameters.AddWithValue("@AESKeyEncrypted", file.AESKeyEncrypted ?? "");
                        cmd.Parameters.AddWithValue("@UploadTime", file.UploadTime);
                        
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Failed to save file metadata", "DbAccess", ex);
                return false;
            }
        }

        #endregion

        #region Call Management

        /// <summary>
        /// Start a new call record
        /// </summary>
        public int StartCall(string caller, string callee)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    string query = @"INSERT INTO Calls (Caller, Callee, StartTime, Status) 
                                   VALUES (@Caller, @Callee, @StartTime, 'Active'); 
                                   SELECT CAST(SCOPE_IDENTITY() as int)";
                    
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Caller", caller);
                        cmd.Parameters.AddWithValue("@Callee", callee);
                        cmd.Parameters.AddWithValue("@StartTime", DateTime.Now);
                        
                        return (int)cmd.ExecuteScalar();
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Failed to start call", "DbAccess", ex);
                return -1;
            }
        }

        /// <summary>
        /// End a call and save recording path
        /// </summary>
        public void EndCall(int callId, string recordingPath)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    string query = @"UPDATE Calls SET EndTime = @EndTime, RecordingPath = @RecordingPath, Status = 'Ended' 
                                   WHERE Id = @Id";
                    
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@EndTime", DateTime.Now);
                        cmd.Parameters.AddWithValue("@RecordingPath", recordingPath ?? "");
                        cmd.Parameters.AddWithValue("@Id", callId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to end call {callId}", "DbAccess", ex);
            }
        }

        #endregion

        #region Database Initialization

        /// <summary>
        /// Initialize database and create tables if they don't exist
        /// </summary>
        public bool InitializeDatabase()
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    
                    // Create Users table
                    ExecuteNonQuery(conn, @"
                        IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
                        CREATE TABLE Users (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            Username NVARCHAR(100) NOT NULL UNIQUE,
                            PasswordHash NVARCHAR(200) NOT NULL,
                            Role NVARCHAR(20) NOT NULL,
                            PublicKey NVARCHAR(MAX) NULL,
                            CreatedAt DATETIME DEFAULT GETDATE(),
                            LastLogin DATETIME NULL
                        )");

                    // Create Messages table
                    ExecuteNonQuery(conn, @"
                        IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Messages')
                        CREATE TABLE Messages (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            Sender NVARCHAR(100),
                            Receiver NVARCHAR(100),
                            CipherText NVARCHAR(MAX),
                            AESKeyEncrypted NVARCHAR(MAX),
                            IV NVARCHAR(50),
                            Timestamp DATETIME DEFAULT GETDATE()
                        )");

                    // Create Files table
                    ExecuteNonQuery(conn, @"
                        IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Files')
                        CREATE TABLE Files (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            FileName NVARCHAR(255),
                            FilePath NVARCHAR(500),
                            FileSize BIGINT,
                            Sender NVARCHAR(100),
                            Receiver NVARCHAR(100),
                            AESKeyEncrypted NVARCHAR(MAX),
                            UploadTime DATETIME DEFAULT GETDATE()
                        )");

                    // Create Calls table
                    ExecuteNonQuery(conn, @"
                        IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Calls')
                        CREATE TABLE Calls (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            Caller NVARCHAR(100),
                            Callee NVARCHAR(100),
                            StartTime DATETIME DEFAULT GETDATE(),
                            EndTime DATETIME NULL,
                            RecordingPath NVARCHAR(500),
                            Status NVARCHAR(50) DEFAULT 'Ended'
                        )");

                    Logger.Info("Database tables initialized successfully", "DbAccess");
                    return true;
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Failed to initialize database", "DbAccess", ex);
                return false;
            }
        }

        private void ExecuteNonQuery(SqlConnection conn, string query)
        {
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.ExecuteNonQuery();
            }
        }

        #endregion
    }
}

