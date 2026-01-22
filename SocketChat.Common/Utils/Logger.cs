using System;
using System.IO;
using System.Text;

namespace SocketChat.Common.Utils
{
    /// <summary>
    /// Simple file logger for application events
    /// </summary>
    public static class Logger
    {
        private static readonly object _lock = new object();
        private static string _logDirectory = Path.Combine(
            Config.DataDirectory, "Logs");
        
        private static string LogFilePath => Path.Combine(_logDirectory, 
            $"SocketChat_{DateTime.Now:yyyyMMdd}.log");

        static Logger()
        {
            // Ensure log directory exists
            if (!Directory.Exists(_logDirectory))
            {
                Directory.CreateDirectory(_logDirectory);
            }
        }

        /// <summary>
        /// Log an informational message
        /// </summary>
        public static void Info(string message, string source = "")
        {
            Log("INFO", message, source);
        }

        /// <summary>
        /// Log a warning message
        /// </summary>
        public static void Warning(string message, string source = "")
        {
            Log("WARN", message, source);
        }

        /// <summary>
        /// Log an error message
        /// </summary>
        public static void Error(string message, string source = "", Exception ex = null)
        {
            string fullMessage = message;
            if (ex != null)
            {
                fullMessage += $"\nException: {ex.GetType().Name}\nMessage: {ex.Message}\nStackTrace: {ex.StackTrace}";
            }
            Log("ERROR", fullMessage, source);
        }

        /// <summary>
        /// Log a debug message (only in debug builds)
        /// </summary>
        public static void Debug(string message, string source = "")
        {
#if DEBUG
            Log("DEBUG", message, source);
#endif
        }

        private static void Log(string level, string message, string source)
        {
            lock (_lock)
            {
                try
                {
                    string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    string sourceInfo = string.IsNullOrEmpty(source) ? "" : $"[{source}] ";
                    string logEntry = $"[{timestamp}] [{level}] {sourceInfo}{message}";

                    // Write to file
                    File.AppendAllText(LogFilePath, logEntry + Environment.NewLine, Encoding.UTF8);

                    // Also write to console for debugging
                    Console.WriteLine(logEntry);
                }
                catch (Exception ex)
                {
                    // If logging fails, write to console
                    Console.WriteLine($"[LOGGER ERROR] {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Set custom log directory
        /// </summary>
        public static void SetLogDirectory(string directory)
        {
            _logDirectory = directory;
            if (!Directory.Exists(_logDirectory))
            {
                Directory.CreateDirectory(_logDirectory);
            }
        }

        /// <summary>
        /// Clear old log files (older than specified days)
        /// </summary>
        public static void ClearOldLogs(int daysToKeep = 30)
        {
            try
            {
                var files = Directory.GetFiles(_logDirectory, "SocketChat_*.log");
                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.CreationTime < DateTime.Now.AddDays(-daysToKeep))
                    {
                        fileInfo.Delete();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error clearing old logs: {ex.Message}");
            }
        }
    }
}

