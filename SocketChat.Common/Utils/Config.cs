using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace SocketChat.Common.Utils
{
    /// <summary>
    /// Configuration manager for application settings
    /// </summary>
    public static class Config
    {
        private static readonly string ConfigDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SocketChat");
        
        private static readonly string ConfigFilePath = Path.Combine(ConfigDirectory, "config.json");
        
        private static Dictionary<string, string> _settings;

        // Default configuration values
        public static class Defaults
        {
            public const string SERVER_IP = "127.0.0.1";
            public const int SERVER_PORT = 8888;
            public const int BUFFER_SIZE = 262144; // 256KB buffer for video frames
            public const int MAX_CLIENTS = 100;
            public const string DB_CONNECTION_STRING = 
                @"Data Source=(LocalDB)\MSSQLLocalDB;Initial Catalog=ChatUsers;Integrated Security=True";
            public const string DATA_DIRECTORY = @"C:\SocketChatData";
            public const string RECORDINGS_DIRECTORY = @"C:\SocketChatData\Recordings";
            public const string FILES_DIRECTORY = @"C:\SocketChatData\Files";
        }

        static Config()
        {
            LoadConfig();
        }

        /// <summary>
        /// Load configuration from file, or create default if not exists
        /// </summary>
        private static void LoadConfig()
        {
            try
            {
                if (!Directory.Exists(ConfigDirectory))
                {
                    Directory.CreateDirectory(ConfigDirectory);
                }

                if (File.Exists(ConfigFilePath))
                {
                    string json = File.ReadAllText(ConfigFilePath);
                    _settings = JsonConvert.DeserializeObject<Dictionary<string, string>>(json) 
                        ?? new Dictionary<string, string>();
                }
                else
                {
                    // Create default configuration
                    _settings = new Dictionary<string, string>
                    {
                        { "ServerIP", Defaults.SERVER_IP },
                        { "ServerPort", Defaults.SERVER_PORT.ToString() },
                        { "BufferSize", Defaults.BUFFER_SIZE.ToString() },
                        { "MaxClients", Defaults.MAX_CLIENTS.ToString() },
                        { "DBConnectionString", Defaults.DB_CONNECTION_STRING },
                        { "DataDirectory", Defaults.DATA_DIRECTORY },
                        { "RecordingsDirectory", Defaults.RECORDINGS_DIRECTORY },
                        { "FilesDirectory", Defaults.FILES_DIRECTORY }
                    };
                    SaveConfig();
                }

                // Ensure directories exist
                EnsureDirectoriesExist();
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to load config: {ex.Message}", "Config", ex);
                _settings = new Dictionary<string, string>();
            }
        }

        /// <summary>
        /// Save configuration to file
        /// </summary>
        public static void SaveConfig()
        {
            try
            {
                string json = JsonConvert.SerializeObject(_settings, Formatting.Indented);
                File.WriteAllText(ConfigFilePath, json);
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to save config: {ex.Message}", "Config", ex);
            }
        }

        /// <summary>
        /// Get configuration value
        /// </summary>
        public static string Get(string key, string defaultValue = "")
        {
            return _settings.ContainsKey(key) ? _settings[key] : defaultValue;
        }

        /// <summary>
        /// Set configuration value
        /// </summary>
        public static void Set(string key, string value)
        {
            _settings[key] = value;
            SaveConfig();
        }

        /// <summary>
        /// Get int configuration value
        /// </summary>
        public static int GetInt(string key, int defaultValue = 0)
        {
            if (_settings.ContainsKey(key) && int.TryParse(_settings[key], out int result))
            {
                return result;
            }
            return defaultValue;
        }

        /// <summary>
        /// Get bool configuration value
        /// </summary>
        public static bool GetBool(string key, bool defaultValue = false)
        {
            if (_settings.ContainsKey(key) && bool.TryParse(_settings[key], out bool result))
            {
                return result;
            }
            return defaultValue;
        }

        /// <summary>
        /// Ensure required directories exist
        /// </summary>
        private static void EnsureDirectoriesExist()
        {
            try
            {
                string dataDir = Get("DataDirectory", Defaults.DATA_DIRECTORY);
                string recordingsDir = Get("RecordingsDirectory", Defaults.RECORDINGS_DIRECTORY);
                string filesDir = Get("FilesDirectory", Defaults.FILES_DIRECTORY);

                if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);
                if (!Directory.Exists(recordingsDir)) Directory.CreateDirectory(recordingsDir);
                if (!Directory.Exists(filesDir)) Directory.CreateDirectory(filesDir);
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to create directories: {ex.Message}", "Config", ex);
            }
        }

        /// <summary>
        /// Get server IP address
        /// </summary>
        public static string ServerIP => Get("ServerIP", Defaults.SERVER_IP);

        /// <summary>
        /// Get server port
        /// </summary>
        public static int ServerPort => GetInt("ServerPort", Defaults.SERVER_PORT);

        /// <summary>
        /// Get buffer size for socket operations
        /// </summary>
        public static int BufferSize => GetInt("BufferSize", Defaults.BUFFER_SIZE);

        /// <summary>
        /// Get maximum number of concurrent clients
        /// </summary>
        public static int MaxClients => GetInt("MaxClients", Defaults.MAX_CLIENTS);

        /// <summary>
        /// Get database connection string
        /// </summary>
        public static string DBConnectionString => Get("DBConnectionString", Defaults.DB_CONNECTION_STRING);

        /// <summary>
        /// Get data directory path
        /// </summary>
        public static string DataDirectory => Get("DataDirectory", Defaults.DATA_DIRECTORY);

        /// <summary>
        /// Get recordings directory path
        /// </summary>
        public static string RecordingsDirectory => Get("RecordingsDirectory", Defaults.RECORDINGS_DIRECTORY);

        /// <summary>
        /// Get files directory path
        /// </summary>
        public static string FilesDirectory => Get("FilesDirectory", Defaults.FILES_DIRECTORY);
    }
}

