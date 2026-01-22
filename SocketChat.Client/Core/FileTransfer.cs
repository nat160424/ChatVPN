using System;
using System.IO;
using SocketChat.Common;
using SocketChat.Common.Utils;

namespace SocketChat.Client.Core
{
    /// <summary>
    /// Handles file transfer operations
    /// </summary>
    public class FileTransfer
    {
        private readonly ClientHandler _client;

        public event Action<string, string> FileReceived; // fileName, filePath

        public FileTransfer(ClientHandler client)
        {
            _client = client;
            _client.FileReceived += OnFileReceived;
        }

        /// <summary>
        /// Send file to another user
        /// </summary>
        public void SendFile(string receiver, string filePath, string receiverPublicKey)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    throw new FileNotFoundException("File not found", filePath);
                }

                string fileName = Path.GetFileName(filePath);
                byte[] fileData = File.ReadAllBytes(filePath);

                _client.SendFile(receiver, fileName, fileData, receiverPublicKey);
                Logger.Info($"File sent: {fileName} to {receiver}", "FileTransfer");
            }
            catch (Exception ex)
            {
                Logger.Error($"Error sending file {filePath}", "FileTransfer", ex);
                throw;
            }
        }

        /// <summary>
        /// Send image file
        /// </summary>
        public void SendImage(string receiver, string imagePath, string receiverPublicKey)
        {
            SendFile(receiver, imagePath, receiverPublicKey);
        }

        /// <summary>
        /// Handle received file
        /// </summary>
        private void OnFileReceived(FileDto fileDto)
        {
            try
            {
                Logger.Info($"OnFileReceived called in FileTransfer: {fileDto.FileName} from {fileDto.Sender}", "FileTransfer");
                
                // Create Files directory at C:\SocketChatData\Files
                string filesDir = @"C:\SocketChatData\Files";
                Logger.Info($"Files directory: {filesDir}", "FileTransfer");
                
                if (!Directory.Exists(filesDir))
                {
                    Directory.CreateDirectory(filesDir);
                    Logger.Info("Files directory created", "FileTransfer");
                }

                // Save file with format: sender_filename
                string newFileName = $"{fileDto.Sender}_{fileDto.FileName}";
                string filePath = Path.Combine(filesDir, newFileName);
                Logger.Info($"Target file path: {filePath}", "FileTransfer");
                
                // If file exists, add timestamp
                if (File.Exists(filePath))
                {
                    string fileNameWithoutExt = Path.GetFileNameWithoutExtension(newFileName);
                    string extension = Path.GetExtension(newFileName);
                    string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
                    filePath = Path.Combine(filesDir, $"{fileNameWithoutExt}_{timestamp}{extension}");
                    Logger.Info($"File exists, using new path: {filePath}", "FileTransfer");
                }

                Logger.Info($"Writing {fileDto.FileData.Length} bytes to file...", "FileTransfer");
                File.WriteAllBytes(filePath, fileDto.FileData);
                Logger.Info("File written successfully", "FileTransfer");
                
                Logger.Info($"Invoking FileReceived event: {fileDto.FileName} → {filePath}", "FileTransfer");
                FileReceived?.Invoke(fileDto.FileName, filePath);
                Logger.Info($"File saved and event fired: {fileDto.FileName} from {fileDto.Sender} → {filePath}", "FileTransfer");
            }
            catch (Exception ex)
            {
                Logger.Error($"Error saving received file: {fileDto?.FileName ?? "unknown"}", "FileTransfer", ex);
            }
        }
    }
}

